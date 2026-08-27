using UnityModManagerNet;

namespace Newspaper
{
    public class Settings : UnityModManager.ModSettings, IDrawable
    {
        [Draw("Show Demonstrator/Museum Locomotive in news?")]
        public bool ShowDemoLocations = true;

        [Draw("Show Demonstrator News More Frequently")]
        public bool ShowDemonstratorNewsFirst = false;

        public override void Save(UnityModManager.ModEntry modEntry)
        {
            Save(this, modEntry);
        }

        public void OnChange()
        { }
    }
}