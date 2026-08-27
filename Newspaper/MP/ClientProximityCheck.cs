using UnityEngine;

namespace Newspaper
{
    public static class ClientProximityCheck
    {
        public static void Tick()
        {
            var playerTransform = PlayerManager.PlayerTransform;
            if (playerTransform == null)
                return;

            BookletCreator_CreateJobOverview_Patch.TryClientProximitySpawn(playerTransform.position, playerTransform.rotation);
        }
    }
}