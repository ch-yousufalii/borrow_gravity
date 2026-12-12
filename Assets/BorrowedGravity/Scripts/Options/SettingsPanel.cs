using UnityEngine;
using UnityEngine.InputSystem;

namespace BorrowGravity
{
    /// <summary>Device-local options shared by the title screen and pause menu.</summary>
    public static class SettingsPanel
    {
        const int Rows = 4;
        static int selected;
        static readonly string[] Labels = { "MOVEMENT", "MUSIC", "MENU SOUNDS", "TOUCH CONTROLS" };

        static void Change(int i, int d)
        {
            switch (i)
            {
                case 0:
                    ControlSettings.Movement = ControlSettings.Movement == MoveStyle.Joystick ? MoveStyle.Arrows : MoveStyle.Joystick;
                    break;
                case 1: SoundSettings.Music += d * SoundSettings.Step; break;
                case 2: SoundSettings.MenuSounds = !SoundSettings.MenuSounds; break;
                case 3: VirtualControls.Visible = !VirtualControls.Visible; break;
            }
            Sfx.PlayMenu(SfxId.Tick, 0.7f, 1.2f);
        }

        static string Value(int i)
        {
            switch (i)
            {
                case 0: return ControlSettings.Movement == MoveStyle.Joystick ? "JOYSTICK" : "ARROWS";
                case 1: return Mathf.RoundToInt(SoundSettings.Music * 100f) + "%";
                case 2: return SoundSettings.MenuSounds ? "ON" : "OFF";
                default: return VirtualControls.Visible ? "ON" : "OFF";
            }
        }

        public static bool HandleKeys()
        {
            if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) keyboard = true;
            if (PlayerKeys.Pressed(Key.Escape) || PlayerKeys.Pressed(Key.Enter) || PlayerKeys.Pressed(Key.NumpadEnter)) return true;
            if (PlayerKeys.Pressed(Key.W) || PlayerKeys.Pressed(Key.UpArrow)) { selected = (selected + Rows - 1) % Rows; Sfx.PlayMenu(SfxId.Tick, 0.5f); }
            if (PlayerKeys.Pressed(Key.S) || PlayerKeys.Pressed(Key.DownArrow)) { selected = (selected + 1) % Rows; Sfx.PlayMenu(SfxId.Tick, 0.5f); }
            if (PlayerKeys.Pressed(Key.A) || PlayerKeys.Pressed(Key.LeftArrow)) Change(selected, -1);
            if (PlayerKeys.Pressed(Key.D) || PlayerKeys.Pressed(Key.RightArrow)) Change(selected, 1);
            return false;
        }

        public static bool Draw(float w, float h)
        {
            // Layout from the HTML design's Options dialog.
            float width = Mathf.Min(w - 26f, 485f);
            const float height = 384f;
            var card = new Rect((w - width) * 0.5f, (h - height) * 0.5f, width, height);
            MenuStyle.Panel(card);
            if (Event.current.type == EventType.MouseMove || Event.current.type == EventType.MouseDown) keyboard = false;
            float x = card.x + 35f, inner = width - 70f, y = card.y + 35f;
            MenuStyle.DialogTitle(new Rect(x, y, inner, 46f), "OPTIONS", 45, TextAnchor.MiddleLeft);
            y += 54f;
            for (int i = 0; i < 2; i++)
            {
                var row = new Rect(x, y, inner, 50f);
                if (row.Contains(Event.current.mousePosition) && Event.current.type == EventType.MouseMove) selected = i;
                if (MenuStyle.Button(new Rect(row.x, row.y + 4f, 48f, 42f), "‹", selected == i && keyboard, cut: i == 0 ? 3 : 2, size: 22)) { selected = i; Change(i, -1); }
                if (MenuStyle.Button(new Rect(row.xMax - 48f, row.y + 4f, 48f, 42f), "›", cut: 1, size: 22)) { selected = i; Change(i, 1); }
                MenuStyle.Text(new Rect(row.x, row.y + 2f, row.width, 14f), i == 0 ? "CONTROLS" : "MUSIC", UIKit.Face.Heavy, 12, MenuStyle.Kicker, 0.12f);
                MenuStyle.Text(new Rect(row.x, row.y + 19f, row.width, 22f), Value(i), UIKit.Face.Display, 17, MenuStyle.Ink);
                if (i == 1) MenuStyle.Progress(new Rect(row.center.x - 104f, row.y + 46f, 208f, 5f), SoundSettings.Music);
                y += i == 0 ? 62f : 74f;
            }
            // Menu sounds: label left, check box right
            var soundRow = new Rect(x, y, inner, 52f);
            MenuStyle.Text(soundRow, "Menu sounds", UIKit.Face.Body, 17, MenuStyle.Ink, 0f, TextAnchor.MiddleLeft);
            var box = new Rect(soundRow.xMax - 20f, soundRow.center.y - 10f, 19f, 19f);
            if (Event.current.type == EventType.Repaint)
            {
                bool on = SoundSettings.MenuSounds;
                GUI.DrawTexture(box, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, on ? MenuStyle.Teal : new Color(0.24f, 0.25f, 0.27f), 0f, 3f);
                GUI.DrawTexture(box, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, new Color(0.55f, 0.6f, 0.62f), 1f, 3f);
                if (on) UIKit.Fill(new Rect(box.x + 5f, box.y + 5f, box.width - 10f, box.height - 10f), new Color(0.03f, 0.08f, 0.14f));
            }
            if (MenuStyle.Click(soundRow)) Change(2, 1);
            if (selected == 2 && keyboard) MenuStyle.FocusRing(soundRow);

            float by = card.yMax - 35f - 48f;
            var touchRect = new Rect(x, by + 2f, 180f, 44f);
            if (MenuStyle.Button(touchRect, "Touch Controls", selected == 3 && keyboard, cut: 3, size: 15)) { selected = 3; Change(3, 1); }
            MenuStyle.Text(new Rect(touchRect.xMax + 12f, touchRect.y, 60f, touchRect.height - 4f), VirtualControls.Visible ? "ON" : "OFF",
                UIKit.Face.Heavy, 13, MenuStyle.Kicker, 0.12f, TextAnchor.MiddleLeft);
            return MenuStyle.Button(new Rect(x + inner - 130f, by, 130f, 48f), "Save", primary: true, size: 21);
        }

        static bool keyboard;
    }
}
