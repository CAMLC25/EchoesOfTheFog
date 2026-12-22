using EchoesOfTheFog.Core;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EchoesOfTheFog.Editor
{
    public static class NarrativeContentSetup
    {
        internal const string VictoryDescription =
            "Chiếc xe cuối cùng đã vượt qua cổng cách ly.\n\n" +
            "Elena đã đưa em gái và những người sống sót rời khỏi vùng phong tỏa. Phía sau họ, Blackwood chìm dần trong màn sương.\n\n" +
            "<i>Nhưng những gì xảy ra bên trong khu vực ấy vẫn còn là một bí ẩn...</i>";

        public static void Apply()
        {
            foreach (string path in new[] { GameScenes.MainMenu, GameScenes.Forest, GameScenes.Village })
            {
                ProjectBackups.PreserveAsset(path, "BeforeNarrativeContent");
                var scene = EditorSceneManager.OpenScene(path);
                foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                {
                    var root = canvas.transform;
                    Set(root, "Reset confirmation/Card/Title", BlackwoodTitleSetup.ResetGameLabel);
                    Set(root, "Reset confirmation/Card/Description", "Toàn bộ mốc lưu chiến dịch sẽ bị xóa. Bạn sẽ phải bắt đầu lại từ màn Rừng.");
                    Set(root, "Story/Story panel/Story body",
                        "Blackwood bị phong tỏa sau một đợt bùng phát bào tử chưa rõ nguồn gốc. Những người nhiễm bệnh dần mất ý thức và lang thang trong khu vực cách ly. Khi tình hình vượt khỏi tầm kiểm soát, quân đội chuẩn bị xóa sổ Blackwood.\n\n" +
                        "Elena, một chuyên viên quân y, tiến vào Blackwood để thu mẫu bào tử phục vụ điều tra và cứu em gái cùng những người sống sót. Một chiếc xe thoát hiểm gần làng là cơ hội cuối cùng để cả nhóm thoát thân.\n\n" +
                        "Trong rừng, hạ 10 Runner và thu mẫu bào tử rơi từ một trong số chúng. Sau đó, lần theo ánh đèn, vượt cầu gỗ và tìm đường vào làng.");
                    Set(root, "Story/Story panel/First objective/First objective heading", "NHIỆM VỤ");
                    if (root.Find("Story/Story panel/Story body") is Transform storyBody)
                        storyBody.GetComponent<TMP_Text>().alignment = TextAlignmentOptions.TopJustified;
                    Set(root, "Story/Story panel/Story cancel hint", "Esc — Trở về menu");
                    Set(root, "Guide/Guide panel/Equipment note", "1 — Rút / cất súng\nE — Dùng hộp cứu thương");
                    Set(root, "Guide/Guide panel/Survival tip",
                        "Runner có thể nghe thấy tiếng súng và tiếng bước chạy.\nHãy giữ khoảng cách và chú ý lượng đạn còn lại.");
                    if (root.Find("Guide/Guide panel") is RectTransform guide)
                    {
                        var equipmentNote = (RectTransform)guide.Find("Equipment note");
                        equipmentNote.sizeDelta = new Vector2(equipmentNote.sizeDelta.x, 64);
                        foreach (var label in guide.GetComponentsInChildren<TMP_Text>(true))
                            if (label.name == "Action(Clone)" && label.text == "Nhặt vật phẩm")
                            {
                                label.text = "Tương tác / nhặt đồ";
                                label.rectTransform.sizeDelta = new Vector2(238, label.rectTransform.sizeDelta.y);
                            }
                    }
                    Set(root, "Pause/Card/Description", "Tiếp tục cuộc hành trình hoặc chơi lại màn này từ đầu.");
                    Set(root, "Game Over/Card/Description", "Elena không thể tiếp tục hành trình. Hãy thử lại để hoàn thành nhiệm vụ.");
                    Set(root, "Leave confirmation/Card/Description", "Tiến trình trong màn hiện tại sẽ mất. Các mốc chiến dịch đã hoàn thành vẫn được lưu.");
                    Set(root, "Forest completed/Forest completed panel/Completed description",
                        "Elena đã thu được mẫu bào tử và đến được làng Blackwood. Những người sống sót vẫn đang chờ phía trước.");
                    if (root.Find("Blackwood victory/Card") is Transform victoryCard)
                        StyleVictoryDescription(victoryCard);
                }
                EditorSceneManager.SaveScene(scene);
            }
        }

        public static void ApplyVictory()
        {
            ProjectBackups.PreserveAsset(GameScenes.Village, "BeforeVictoryNarrative");
            var scene = EditorSceneManager.OpenScene(GameScenes.Village);
            foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (canvas.transform.Find("Blackwood victory/Card") is not Transform card) continue;
                StyleVictoryDescription(card);
                EditorSceneManager.SaveScene(scene);
                return;
            }
            throw new System.InvalidOperationException("Blackwood victory card is missing.");
        }

        internal static void StyleVictoryDescription(Transform card)
        {
            var description = card.Find("Description").GetComponent<TMP_Text>();
            description.richText = true;
            description.text = VictoryDescription;
            description.alignment = TextAlignmentOptions.Center;
            description.fontSize = 23;
            description.margin = Vector4.zero;
            ((RectTransform)card).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 610);
            var rect = description.rectTransform;
            rect.anchoredPosition = new Vector2(48, -145);
            rect.sizeDelta = new Vector2(624, 280);
            ((RectTransform)card.Find("VictoryMenuButton")).anchoredPosition = new Vector2(100, -462);
        }

        private static void Set(Transform root, string path, string content)
        {
            if (root.Find(path) is Transform item)
                item.GetComponent<TMP_Text>().text = content;
        }
    }
}
