namespace FleetDuel.CloudCode
{
    /// <summary>Reply of the spike endpoint: proves the call is authenticated and the shared Core runs on the server.</summary>
    public sealed class PingResponse
    {
        public string Message { get; set; }
        public string PlayerId { get; set; }
        public int GridSize { get; set; }
        public int FleetSize { get; set; }
        public string ServerTimeUtc { get; set; }
    }
}
