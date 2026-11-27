using System;
using System.IO;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Deadzone.EditorTools
{
    internal static class HudHeaderLayout
    {
        private const string ArtFolder = EditorPaths.Root + "/Art/UI";
        private const string TilePath = ArtFolder + "/HudPlate.png";
        private static readonly Color Panel = UIColors.Hex("#182530");
        private static readonly Color Border = UIColors.Hex("#3B4D5B");
        private static readonly Color Primary = UIColors.Hex("#F4F7FA");
        private static readonly Color Secondary = UIColors.Hex("#B3C2CE");
        private static readonly Color Amber = UIColors.Hex("#F2CB77");

        public static int Apply(Transform top)
        {
            Sprite tile = LoadPlate();
            var background = top.GetComponent<Image>();
            background.color = UIColors.Hex("#101820");
            DisableOutline(background);

            Image commandFrame = PanelImage(top, "CommandFrame");
            commandFrame.transform.SetAsFirstSibling();
            PlaceHorizontal(commandFrame.rectTransform, 18f, 18f, 16f, 161f);
            StylePlate(commandFrame, tile, Border, Panel);
            Image divider = PanelImage(top, "HeaderDivider");
            divider.color = UIColors.Hex("#947449");
            UIFactory.Place(divider.rectTransform, Vector2.zero, Vector2.right, new Vector2(0.5f, 0f),
                Vector2.zero, new Vector2(0f, 2f));

            StyleProfile(top, tile);
            StyleActions(top, tile);

            RectTransform row = (RectTransform)top.Find("ResourceRow");
            UIFactory.Place(row, Vector2.zero, Vector2.right, new Vector2(0.5f, 0f),
                new Vector2(0f, 15f), new Vector2(-26f, 86f));
            int index = 0;
            foreach (Transform counter in row)
            {
                const string prefix = "Counter_";
                if (!counter.name.StartsWith(prefix, StringComparison.Ordinal) ||
                    !Enum.TryParse(counter.name.Substring(prefix.Length), out ResourceType resource)) continue;
                UIFactory.Slot((RectTransform)counter, index++, 6, 5f, 0f);
                StyleCounter(counter, resource, tile);
            }
            return index;
        }

        private static void StyleProfile(Transform top, Sprite tile)
        {
            Image avatar = top.Find("Avatar").GetComponent<Image>();
            PlaceTop(avatar.rectTransform, 36f, 37f, 116f, 116f);
            DisableOutline(avatar);
            StylePlate(avatar, tile, UIColors.Hex("#92734C"), UIColors.Hex("#10171B"));
            HideChild(avatar.transform, "AvatarText");
            HideChild(avatar.transform, "AvatarFrame");
            HideChild(avatar.transform, "LevelBadge");
            Image portrait = PanelImage(avatar.transform, "CommanderPortrait");
            Inset(portrait.rectTransform, 9f);
            SetIcon(portrait, UiIcons.Get("avatar_cmd"));

            TextMeshProUGUI player = TextAt(top, "PlayerName", Primary, 48f);
            PlaceHorizontal(player.rectTransform, 175f, 320f, 37f, 56f);
            UIFactory.AutoSize(player, 26f, 48f);

            TextMeshProUGUI level = TextAt(top, "Level", Secondary, 28f);
            PlaceTop(level.rectTransform, 175f, 102f, 158f, 43f);
            UIFactory.AutoSize(level, 20f, 28f);

            Image powerPlate = PanelImage(top, "PowerPlate");
            powerPlate.transform.SetSiblingIndex(1);
            PlaceTop(powerPlate.rectTransform, 340f, 101f, 204f, 45f);
            StylePlate(powerPlate, tile, UIColors.Hex("#715637"), UIColors.Hex("#32291E"));

            Image powerIcon = PanelImage(top, "PowerIcon");
            PlaceTop(powerIcon.rectTransform, 352f, 109f, 28f, 28f);
            SetIcon(powerIcon, UiIcons.Get("hud_power"));

            TextMeshProUGUI power = TextAt(top, "Power", Amber, 26f);
            PlaceTop(power.rectTransform, 389f, 102f, 146f, 43f);
            UIFactory.AutoSize(power, 18f, 26f);
        }

        private static void StyleActions(Transform top, Sprite tile)
        {
            Image vip = top.Find("VipBadge").GetComponent<Image>();
            PlaceRight(vip.rectTransform, 133f, 61f, 153f, 68f);
            DisableOutline(vip);
            StylePlate(vip, tile, UIColors.Hex("#B18547"), UIColors.Hex("#2E2519"));
            Image vipIcon = PanelImage(vip.transform, "VipIcon");
            PlaceTop(vipIcon.rectTransform, 10f, 12f, 43f, 43f);
            SetIcon(vipIcon, UiIcons.Get("hud_vip"));
            TextMeshProUGUI vipText = TextAt(vip.transform, "VipText", Amber, 31f);
            PlaceHorizontal(vipText.rectTransform, 54f, 10f, 5f, 58f);
            vipText.fontStyle = FontStyles.Bold;
            UIFactory.AutoSize(vipText, 20f, 31f);

            Transform settings = top.Find("SettingsButton");
            if (settings == null) settings = top.Find("SaveButton");
            settings.name = "SettingsButton";
            Image gearButton = settings.GetComponent<Image>();
            PlaceRight(gearButton.rectTransform, 36f, 51f, 88f, 88f);
            DisableOutline(gearButton);
            StylePlate(gearButton, tile, UIColors.Hex("#50697A"), UIColors.Hex("#202F3B"));
            HideChild(settings, "Label");
            Image gear = PanelImage(settings, "GearIcon");
            Inset(gear.rectTransform, 20f);
            SetIcon(gear, UiIcons.Get("hud_gear"));
        }

        private static void StyleCounter(Transform counter, ResourceType resource, Sprite tile)
        {
            Color accent = resource switch
            {
                ResourceType.Food => UIColors.Hex("#AED488"),
                ResourceType.Wood => UIColors.Hex("#DFB189"),
                ResourceType.Steel => UIColors.Hex("#BCCDD8"),
                ResourceType.Fuel => UIColors.Hex("#FFB17B"),
                ResourceType.Gold => Amber,
                ResourceType.Diamonds => UIColors.Hex("#8AD9F9"),
                _ => Secondary
            };
            Image card = counter.GetComponent<Image>();
            DisableOutline(card);
            StylePlate(card, tile, Border, Panel);
            Image well = PanelImage(counter, "IconWell");
            well.transform.SetSiblingIndex(1);
            PlaceTop(well.rectTransform, 8f, 19f, 48f, 48f);
            StylePlate(well, tile, UIColors.WithAlpha(accent, 0.4f), UIColors.Hex("#101820"));

            Image icon = counter.Find("Icon").GetComponent<Image>();
            PlaceTop(icon.rectTransform, 12f, 23f, 40f, 40f);
            SetIcon(icon, UiIcons.Get(UiIcons.ForResource(resource)));
            HideChild(icon.transform, "Code");

            TextMeshProUGUI amount = TextAt(counter, "Value", Primary, 33f);
            PlaceHorizontal(amount.rectTransform, 65f, 8f, 36f, 39f);
            UIFactory.AutoSize(amount, 19f, 33f);

            string key = "res." + resource.ToString().ToLowerInvariant();
            Transform title = counter.Find("ResourceName");
            if (title == null)
            {
                var label = UIFactory.Text("ResourceName", counter, Loc.T(key), 22f, accent, TextAlignmentOptions.Left);
                label.gameObject.AddComponent<LocalizedText>().SetKey(key);
            }
            TextMeshProUGUI name = TextAt(counter, "ResourceName", accent, 22f);
            PlaceHorizontal(name.rectTransform, 65f, 8f, 10f, 25f);
            UIFactory.AutoSize(name, 16f, 22f);
        }

        private static TextMeshProUGUI TextAt(Transform parent, string name, Color color, float size)
        {
            var text = parent.Find(name).GetComponent<TextMeshProUGUI>();
            text.color = color;
            text.fontSize = size;
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.margin = Vector4.zero;
            return text;
        }

        private static Image PanelImage(Transform parent, string name)
        {
            Transform existing = parent.Find(name);
            return existing != null ? existing.GetComponent<Image>() : UIFactory.Panel(name, parent, Color.white, false);
        }

        private static void StylePlate(Image image, Sprite tile, Color border, Color fill)
        {
            image.sprite = tile;
            image.type = Image.Type.Sliced;
            image.color = border;
            Image surface = PanelImage(image.transform, "Surface");
            surface.transform.SetAsFirstSibling();
            Inset(surface.rectTransform, 2f);
            surface.sprite = tile;
            surface.type = Image.Type.Sliced;
            surface.color = fill;
        }

        private static void SetIcon(Image image, Sprite sprite)
        {
            image.sprite = sprite;
            image.type = Image.Type.Simple;
            image.color = Color.white;
            image.preserveAspect = true;
            image.raycastTarget = false;
        }

        private static void DisableOutline(Image image)
        {
            if (image.TryGetComponent(out Outline outline)) outline.enabled = false;
        }

        private static void HideChild(Transform parent, string name)
        {
            Transform child = parent.Find(name);
            if (child != null) child.gameObject.SetActive(false);
        }

        private static void Inset(RectTransform rect, float inset)
        {
            UIFactory.Stretch(rect);
            rect.offsetMin = Vector2.one * inset;
            rect.offsetMax = -rect.offsetMin;
        }

        private static void PlaceHorizontal(RectTransform rect, float left, float right, float top, float height) =>
            UIFactory.Place(rect, Vector2.up, Vector2.one, new Vector2(0f, 1f),
                new Vector2(left, -top), new Vector2(-left - right, height));

        private static void PlaceTop(RectTransform rect, float left, float top, float width, float height) =>
            UIFactory.Place(rect, Vector2.up, Vector2.up, Vector2.up,
                new Vector2(left, -top), new Vector2(width, height));

        private static void PlaceRight(RectTransform rect, float right, float top, float width, float height) =>
            UIFactory.Place(rect, Vector2.one, Vector2.one, Vector2.one,
                new Vector2(-right, -top), new Vector2(width, height));

        private static Sprite LoadPlate()
        {
            Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(TilePath);
            if (existing != null) return existing;

            EditorPaths.EnsureFolder(ArtFolder);
            const int size = 32;
            const float cut = 9f;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int edgeX = Mathf.Min(x, size - 1 - x);
                    int edgeY = Mathf.Min(y, size - 1 - y);
                    byte alpha = (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(edgeX + edgeY + 1.5f - cut));
                    pixels[y * size + x] = new Color32(255, 255, 255, alpha);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            File.WriteAllBytes(TilePath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(TilePath, ImportAssetOptions.ForceSynchronousImport);

            var importer = (TextureImporter)AssetImporter.GetAtPath(TilePath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = Vector4.one * 10f;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(TilePath);
        }
    }
}
