using UnityEngine;

namespace SafehouseLedger;

internal static class ContainerPeekOverlay
{
    private static GUIStyle _titleStyle;
    private static GUIStyle _summaryStyle;
    private static GUIStyle _nameStyle;
    private static GUIStyle _rightStyle;
    private static GUIStyle _footerStyle;
    private static int _cachedFontSize = -1;

    private static readonly Color TitleColor = new(0.95f, 0.96f, 0.98f, 1.0f);
    private static readonly Color SummaryColor = new(0.68f, 0.74f, 0.80f, 0.95f);
    private static readonly Color NormalItemColor = new(0.89f, 0.91f, 0.94f, 1.0f);
    private static readonly Color WaterItemColor = new(0.58f, 0.85f, 0.98f, 1.0f);
    private static readonly Color LowCondColor = new(0.94f, 0.76f, 0.40f, 1.0f);
    private static readonly Color RuinedColor = new(0.86f, 0.42f, 0.40f, 1.0f);
    private static readonly Color CuredColor = new(0.60f, 0.86f, 0.64f, 1.0f);
    private static readonly Color SaltColor = new(0.78f, 0.88f, 0.96f, 1.0f);
    private static readonly Color RightMetaColor = new(0.76f, 0.81f, 0.86f, 0.95f);
    private static readonly Color FooterColor = new(0.64f, 0.70f, 0.76f, 0.90f);

    public static void Draw(PeekSnapshot snapshot)
    {
        if (snapshot == null || snapshot.IsEmpty)
            return;

        Settings settings = Settings.Instance;
        float scale = Mathf.Clamp(Screen.height / 1080f, 0.75f, 2.25f);
        int fontSize = Mathf.Clamp(Mathf.RoundToInt(settings.PeekFontSize * scale), 10, 40);
        EnsureStyles(fontSize);

        float padX = 12f * scale;
        float padY = 10f * scale;
        float rowHeight = Mathf.Ceil(fontSize * 1.48f);
        float headerHeight = Mathf.Ceil(fontSize * 1.55f);
        float dividerGap = 6f * scale;
        float footerHeight = snapshot.HiddenCount > 0 ? Mathf.Ceil(fontSize * 1.38f) : 0f;

        float panelWidth = Mathf.Clamp(settings.PeekPanelWidth * scale, 180f * scale, Screen.width * 0.48f);
        float innerWidth = panelWidth - (padX * 2f);

        float panelHeight = padY * 2f;
        if (settings.PeekShowHeader)
            panelHeight += headerHeight + dividerGap;
        panelHeight += snapshot.VisibleRows.Count * rowHeight;
        if (snapshot.HiddenCount > 0)
            panelHeight += (3f * scale) + footerHeight;

        float cx = Screen.width * 0.5f;
        float cy = Screen.height * 0.5f;
        float offX = settings.PeekOffsetX * scale;
        float offY = settings.PeekOffsetY * scale;

        float x = settings.PeekAnchor switch
        {
            PeekPanelAnchor.LeftOfCrosshair => cx - panelWidth - offX,
            PeekPanelAnchor.BelowCrosshair => cx - (panelWidth * 0.5f) + offX,
            _ => cx + offX,
        };

        float y = settings.PeekAnchor switch
        {
            PeekPanelAnchor.BelowCrosshair => cy + offY,
            _ => cy - (panelHeight * 0.5f) + offY,
        };

        float margin = 16f * scale;
        x = Mathf.Clamp(x, margin, Math.Max(margin, Screen.width - panelWidth - margin));
        y = Mathf.Clamp(y, margin, Math.Max(margin, Screen.height - panelHeight - margin));

        Color prevColor = GUI.color;
        float opacity = Mathf.Clamp(settings.PeekBackgroundOpacity, 0.25f, 0.98f);

        try
        {
            var panelRect = new Rect(x, y, panelWidth, panelHeight);

            FillRect(new Rect(panelRect.x - 1f, panelRect.y - 1f, panelRect.width + 2f, panelRect.height + 2f),
                new Color(0.0f, 0.0f, 0.0f, opacity * 0.55f));
            FillRect(panelRect, new Color(0.05f, 0.06f, 0.08f, opacity));
            DrawBorder(panelRect, 1f, new Color(0.75f, 0.80f, 0.86f, opacity * 0.26f));

            float cursorY = y + padY;

            if (settings.PeekShowHeader)
            {
                float summaryWidth = _summaryStyle.CalcSize(new GUIContent(snapshot.Summary)).x + (8f * scale);
                summaryWidth = Mathf.Min(summaryWidth, innerWidth * 0.52f);
                float titleWidth = Math.Max(40f * scale, innerWidth - summaryWidth);

                string titleText = Elide(snapshot.Title, _titleStyle, titleWidth);
                GUI.color = TitleColor;
                GUI.Label(new Rect(x + padX, cursorY, titleWidth, headerHeight), titleText, _titleStyle);

                GUI.color = SummaryColor;
                GUI.Label(new Rect(x + padX + titleWidth, cursorY, summaryWidth, headerHeight), snapshot.Summary, _summaryStyle);

                cursorY += headerHeight;
                FillRect(new Rect(x + padX, cursorY + (1f * scale), innerWidth, Math.Max(1f, scale)),
                    new Color(1f, 1f, 1f, 0.14f));
                cursorY += dividerGap;
            }

            float maxRightWidth = 0f;
            for (int i = 0; i < snapshot.VisibleRows.Count; i++)
            {
                float w = _rightStyle.CalcSize(new GUIContent(snapshot.VisibleRows[i].RightText)).x;
                if (w > maxRightWidth)
                    maxRightWidth = w;
            }

            float colGap = 10f * scale;
            float rightWidth = Mathf.Clamp(maxRightWidth + (4f * scale), 30f * scale, innerWidth * 0.48f);
            float nameWidth = Math.Max(40f * scale, innerWidth - rightWidth - colGap);

            for (int i = 0; i < snapshot.VisibleRows.Count; i++)
            {
                PeekRow row = snapshot.VisibleRows[i];

                if ((i & 1) == 1)
                {
                    FillRect(new Rect(x + (4f * scale), cursorY, panelWidth - (8f * scale), rowHeight),
                        new Color(1f, 1f, 1f, 0.035f));
                }

                string itemText = Elide(row.Name, _nameStyle, nameWidth);
                Color toneColor = GetToneColor(row.Tone);
                GUI.color = toneColor;
                GUI.Label(new Rect(x + padX, cursorY, nameWidth, rowHeight), itemText, _nameStyle);

                GUI.color = row.Tone == PeekItemTone.Normal ? RightMetaColor : toneColor;
                GUI.Label(new Rect(x + padX + nameWidth + colGap, cursorY, rightWidth, rowHeight), row.RightText, _rightStyle);

                cursorY += rowHeight;
            }

            if (snapshot.HiddenCount > 0)
            {
                cursorY += 3f * scale;
                string word = snapshot.HiddenCount == 1 ? "item" : "items";
                GUI.color = FooterColor;
                GUI.Label(new Rect(x + padX, cursorY, innerWidth, footerHeight),
                    $"+{snapshot.HiddenCount} more {word}", _footerStyle);
            }
        }
        finally
        {
            GUI.color = prevColor;
        }
    }

    private static Color GetToneColor(PeekItemTone tone) => tone switch
    {
        PeekItemTone.Water => WaterItemColor,
        PeekItemTone.LowCondition => LowCondColor,
        PeekItemTone.Ruined => RuinedColor,
        PeekItemTone.Cured => CuredColor,
        PeekItemTone.Salt => SaltColor,
        _ => NormalItemColor,
    };

    private static void FillRect(Rect rect, Color color)
    {
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
    }

    private static void DrawBorder(Rect rect, float thickness, Color color)
    {
        GUI.color = color;
        GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, thickness), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(rect.x, rect.y, thickness, rect.height), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height), Texture2D.whiteTexture);
    }

    private static string Elide(string text, GUIStyle style, float maxWidth)
    {
        if (string.IsNullOrEmpty(text))
            return string.Empty;

        if (style.CalcSize(new GUIContent(text)).x <= maxWidth)
            return text;

        const string ellipsis = "...";
        int low = 0;
        int high = text.Length;
        while (low < high)
        {
            int mid = (low + high + 1) / 2;
            string candidate = text.Substring(0, mid).TrimEnd() + ellipsis;
            if (style.CalcSize(new GUIContent(candidate)).x <= maxWidth)
                low = mid;
            else
                high = mid - 1;
        }

        return low > 0 ? text.Substring(0, low).TrimEnd() + ellipsis : ellipsis;
    }

    private static void EnsureStyles(int fontSize)
    {
        if (_titleStyle != null && _cachedFontSize == fontSize)
            return;

        _cachedFontSize = fontSize;

        _titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = fontSize + 1,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft,
            wordWrap = false,
            clipping = TextClipping.Clip,
            richText = false,
        };
        _titleStyle.normal.textColor = Color.white;

        _summaryStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = Math.Max(10, fontSize - 1),
            fontStyle = FontStyle.Normal,
            alignment = TextAnchor.MiddleRight,
            wordWrap = false,
            clipping = TextClipping.Clip,
            richText = false,
        };
        _summaryStyle.normal.textColor = Color.white;

        _nameStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = fontSize,
            fontStyle = FontStyle.Normal,
            alignment = TextAnchor.MiddleLeft,
            wordWrap = false,
            clipping = TextClipping.Clip,
            richText = false,
        };
        _nameStyle.normal.textColor = Color.white;

        _rightStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = Math.Max(10, fontSize - 1),
            fontStyle = FontStyle.Normal,
            alignment = TextAnchor.MiddleRight,
            wordWrap = false,
            clipping = TextClipping.Clip,
            richText = false,
        };
        _rightStyle.normal.textColor = Color.white;

        _footerStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = Math.Max(10, fontSize - 1),
            fontStyle = FontStyle.Italic,
            alignment = TextAnchor.MiddleLeft,
            wordWrap = false,
            clipping = TextClipping.Clip,
            richText = false,
        };
        _footerStyle.normal.textColor = Color.white;
    }
}
