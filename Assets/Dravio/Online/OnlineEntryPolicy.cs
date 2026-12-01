namespace Dravio.Online
{
    // The published backend currently hosts one logical world. A server list is not a shard allocator.
    public static class OnlineEntryPolicy
    {
        public const string ServerId="S01";
        public const string ServerName="Khởi Nguyên";
        public const string Region="Asia · Seoul";
        public const string Contract="world_open_v5";
        public static bool IsServer(string id)=>string.Equals(id,ServerId,System.StringComparison.Ordinal);
        // No local fallback, or gameplay entry on Auth alone. Busy refreshes may retain a previously admitted world.
        public static bool ShowWorld(bool previouslyAdmitted,bool ready,bool hasSnapshot,bool reconnecting)
            =>hasSnapshot&&(ready||(previouslyAdmitted&&reconnecting));
    }
}
