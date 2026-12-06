#!/usr/bin/env python3
"""
Scripted second player for two-player online tests (no second phone needed).

Talks to the same Unity Gaming Services as the game: anonymous sign-in, Lobby, and the SeaBattle Cloud Code
endpoints. Usage:

  second_player.py PROJECT_ID join CODE   [--mode play|idle|forfeit|resume-quit]
  second_player.py PROJECT_ID quick       [--mode ...]
  second_player.py PROJECT_ID host        [--mode ...]     # creates a private room, prints CODE, waits

Modes: play (default; plays to the end), idle (places the fleet, then never fires -> exercises the 30 s timeout),
forfeit (plays a few shots, then forfeits).
Only the standard library is used.
"""
import argparse, json, random, sys, time, urllib.request, urllib.error

ENV = "production"
SHIPS = [("carrier", 5), ("battleship", 4), ("cruiser", 3), ("submarine", 3), ("destroyer", 2)]


def http(method, url, body=None, headers=None):
    data = None if body is None else json.dumps(body).encode()
    req = urllib.request.Request(url, data=data, method=method, headers=dict({"Content-Type": "application/json"}, **(headers or {})))
    try:
        with urllib.request.urlopen(req, timeout=30) as r:
            text = r.read().decode()
            return json.loads(text) if text else {}
    except urllib.error.HTTPError as e:
        raise RuntimeError("%s %s -> %s %s" % (method, url, e.code, e.read().decode()[:300]))


class Player:
    def __init__(self, project):
        self.project = project
        auth = http("POST", "https://player-auth.services.api.unity.com/v1/authentication/anonymous", {},
                    {"ProjectId": project, "UnityEnvironment": ENV})
        self.token = auth["idToken"]
        self.id = auth["user"]["id"]

    def headers(self):
        return {"Authorization": "Bearer " + self.token, "ProjectId": self.project, "UnityEnvironment": ENV}

    def lobby(self, method, path, body=None):
        return http(method, "https://lobby.services.api.unity.com/v1" + path, body, self.headers())

    def call(self, function, **params):
        url = "https://cloud-code.services.api.unity.com/v1/projects/%s/modules/SeaBattle/%s" % (self.project, function)
        out = http("POST", url, {"params": params}, self.headers())
        return out.get("output", out)


def g(d, name, default=None):
    if d is None:
        return default
    for k in (name, name[0].lower() + name[1:], name.lower()):
        if k in d:
            return d[k]
    return default


def random_fleet(rng):
    while True:
        occupied, ships, ok = set(), [], True
        for type_id, length in SHIPS:
            for _ in range(200):
                vertical = rng.random() < 0.5
                x = rng.randrange(0, 10 - (0 if vertical else length - 1))
                y = rng.randrange(0, 10 - (length - 1 if vertical else 0))
                cells = [(x, y + i) if vertical else (x + i, y) for i in range(length)]
                near = {(cx + dx, cy + dy) for cx, cy in cells for dx in (-1, 0, 1) for dy in (-1, 0, 1)}
                if not near & occupied:
                    occupied |= set(cells)
                    ships.append({"type": type_id, "x": x, "y": y, "vertical": vertical})
                    break
            else:
                ok = False
                break
        if ok:
            return ships


def log(*a):
    print(time.strftime("%H:%M:%S"), *a, flush=True)


def play(p, match_id, mode, seed):
    rng = random.Random(seed)
    resp = p.call("CreateMatch", lobbyId=match_id, playerName="Script Bot %d" % seed)
    log("CreateMatch:", g(resp, "Error"), g(g(resp, "View"), "Phase"))
    resp = p.call("SubmitFleet", matchId=match_id, ships=random_fleet(rng))
    log("SubmitFleet:", g(resp, "Error"))
    tried, targets, shots_done = set(), [], 0
    deadline = time.time() + 600
    while time.time() < deadline:
        resp = p.call("GetMatchView", matchId=match_id)
        v = g(resp, "View")
        if g(resp, "Error") or v is None:
            log("view error:", g(resp, "Error"), g(resp, "Detail"))
            return
        phase = g(v, "Phase")
        if phase == "Finished":
            log("FINISHED winner=%s reason=%s shots=%d" % (g(v, "Winner"), g(v, "EndReason"), len(g(v, "Shots", []))))
            return
        if phase == "Battle" and g(v, "YourTurn"):
            if mode == "idle":
                time.sleep(2)
                continue
            if mode == "forfeit" and shots_done >= 4:
                log("forfeiting")
                p.call("Forfeit", matchId=match_id)
                return
            for s in g(v, "Shots", []):
                if g(s, "ByMe"):
                    tried.add((g(s, "X"), g(s, "Y")))
            while targets and targets[0] in tried:
                targets.pop(0)
            if targets:
                x, y = targets.pop(0)
            else:
                x, y = rng.choice([(x, y) for x in range(10) for y in range(10) if (x, y) not in tried and (x + y) % 2 == 0] or
                                  [(x, y) for x in range(10) for y in range(10) if (x, y) not in tried])
            r = p.call("Fire", matchId=match_id, x=x, y=y, clientShotId="py%d-%d-%d" % (seed, x, y))
            tried.add((x, y))
            shots_done += 1
            last = [s for s in g(g(r, "View"), "Shots", []) if g(s, "ByMe") and g(s, "X") == x and g(s, "Y") == y]
            result = g(last[0], "Result") if last else "?"
            log("fire %d,%d -> %s %s" % (x, y, result, g(r, "Error") or ""))
            if result == "Hit":
                targets = [(x + dx, y + dy) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)) if 0 <= x + dx < 10 and 0 <= y + dy < 10] + targets
            elif result == "Sunk":
                targets = []
            continue
        time.sleep(1.5)
    log("gave up waiting")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("project")
    ap.add_argument("action", choices=["join", "quick", "host"])
    ap.add_argument("code", nargs="?")
    ap.add_argument("--mode", default="play", choices=["play", "idle", "forfeit"])
    ap.add_argument("--seed", type=int, default=7)
    a = ap.parse_args()
    p = Player(a.project)
    log("signed in as", p.id)
    if a.action == "join":
        lobby = p.lobby("POST", "/joinbycode", {"lobbyCode": a.code})
        match_id = lobby["id"]
        log("joined lobby", match_id)
    elif a.action == "quick":
        lobby = p.lobby("POST", "/quickjoin", {})
        match_id = lobby["id"]
        log("quick-joined lobby", match_id)
    else:
        lobby = p.lobby("POST", "/create", {"name": "Sea Battle", "maxPlayers": 2, "isPrivate": True})
        match_id = lobby["id"]
        print("ROOM CODE:", lobby["lobbyCode"], flush=True)
        while len(p.lobby("GET", "/" + match_id)["players"]) < 2:
            p.lobby("POST", "/%s/heartbeat" % match_id)
            time.sleep(2)
    play(p, match_id, a.mode, a.seed)


if __name__ == "__main__":
    main()
