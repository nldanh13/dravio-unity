using System;
namespace Dravio.Online
{
    // Input and display rules only. No changes to the authoritative server snapshot.
    public static class OnlineWorldInteractionPolicy
    {
        public static bool AcceptTap(bool startedOnWorld,bool endedOnWorld,bool samePointer,bool singlePointer,float displacementSquared,float slop)
            =>startedOnWorld&&endedOnWorld&&samePointer&&singlePointer&&slop>0&&displacementSquared>=0&&displacementSquared<=slop*slop;
        public static bool CanWander(bool ready,bool live,bool interacting,bool safePath)
            =>ready&&live&&!interacting&&safePath;
        public static bool RetainSpawn(string previousHabitat,string confirmedHabitat,bool valid)
            =>valid&&!string.IsNullOrEmpty(confirmedHabitat)&&string.Equals(previousHabitat,confirmedHabitat,StringComparison.Ordinal);
    }
}
