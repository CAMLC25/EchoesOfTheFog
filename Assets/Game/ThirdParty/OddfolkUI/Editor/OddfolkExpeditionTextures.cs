using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace OddfolkUI.Editor
{
    internal static class OddfolkExpeditionTextures
    {
        private const string Prefix = "Assets/Game/ThirdParty/OddfolkUI/Resources/OddfolkUI/";
        internal static readonly IReadOnlyDictionary<string, bool> Entries = new ReadOnlyDictionary<string, bool>(
            new Dictionary<string, bool>
            {
                { "ExpeditionWoods.png", false },
                { "KeeperWoods.png", true },
                { "SceneKeeperWoods.png", true },
                { "ExpeditionRewardWoods.png", true },
                { "ExpeditionEmptyWoods.png", true },
                { "ExpeditionGarden.png", false },
                { "KeeperGarden.png", true },
                { "SceneKeeperGarden.png", true },
                { "ExpeditionKeyGarden.png", true },
                { "ExpeditionResourceGarden.png", true },
                { "ExpeditionRewardGarden.png", true },
                { "ExpeditionEmptyGarden.png", true },
                { "ExpeditionCauseway.png", false },
                { "KeeperCauseway.png", true },
                { "SceneKeeperCauseway.png", true },
                { "ExpeditionKeyCauseway.png", true },
                { "ExpeditionResourceCauseway.png", true },
                { "ExpeditionRewardCauseway.png", true },
                { "ExpeditionEmptyCauseway.png", true },
                { "PowerCellTool.png", true },
                { "RelicTool.png", true },
                { "ExpeditionTonicWoods.png", true },
                { "ExpeditionTonicGarden.png", true },
                { "ExpeditionTonicCauseway.png", true },
            });
        internal static bool TryGetAlpha(string assetPath, out bool alpha)
        {
            alpha = false;
            return assetPath.StartsWith(Prefix, System.StringComparison.Ordinal)
                && Entries.TryGetValue(assetPath.Substring(Prefix.Length), out alpha);
        }
    }
}
