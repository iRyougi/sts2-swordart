using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using sts2swordart.Net;

namespace sts2swordart.Ui;

public static class MapLeaderboardView
{
    private const string PanelName = "SwordArtLeaderboard";
    private const string RowsPath = "Margin/Content/Rows";

    private static WeakReference<NMapScreen>? _activeScreen;
    private static bool _subscribed;
    private static bool _isMultiplayerMode;

    public static void EnsureCreated(NMapScreen screen)
    {
        _activeScreen = new WeakReference<NMapScreen>(screen);
        if (!_subscribed)
        {
            ScoreExchange.RankingChanged += OnRankingChanged;
            _subscribed = true;
        }

        if (screen.GetNodeOrNull<PanelContainer>(PanelName) != null)
        {
            return;
        }

        var panel = new PanelContainer
        {
            Name = PanelName,
            Visible = false,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        panel.SetAnchorsPreset(Control.LayoutPreset.TopRight);
        panel.OffsetLeft = -410f;
        panel.OffsetTop = 140f;
        panel.OffsetRight = -30f;
        panel.OffsetBottom = 430f;

        var margin = new MarginContainer { Name = "Margin" };
        margin.AddThemeConstantOverride("margin_left", 18);
        margin.AddThemeConstantOverride("margin_top", 14);
        margin.AddThemeConstantOverride("margin_right", 18);
        margin.AddThemeConstantOverride("margin_bottom", 14);

        var content = new VBoxContainer { Name = "Content" };
        content.AddThemeConstantOverride("separation", 8);

        var title = new Label
        {
            Name = "Title",
            Text = SwordArtText.LeaderboardTitle,
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        title.AddThemeFontSizeOverride("font_size", 24);

        var separator = new HSeparator();
        var rows = new VBoxContainer { Name = "Rows" };
        rows.AddThemeConstantOverride("separation", 5);

        content.AddChildSafely(title);
        content.AddChildSafely(separator);
        content.AddChildSafely(rows);
        margin.AddChildSafely(content);
        panel.AddChildSafely(margin);
        screen.AddChildSafely(panel);
    }

    public static void SetMode(NMapScreen screen, bool visible, bool isMultiplayer)
    {
        EnsureCreated(screen);
        _isMultiplayerMode = isMultiplayer;

        var panel = screen.GetNodeOrNull<PanelContainer>(PanelName);
        if (panel != null)
        {
            panel.Visible = visible;
        }
    }

    public static void RenderSolo(NMapScreen screen, ScoreEntry? mine)
    {
        ReplaceRows(
            screen,
            new[] { MapLeaderboardModel.CreateSoloRow(mine, SwordArtText.CurrentScore) });
    }

    public static void RenderMultiplayer(NMapScreen screen)
    {
        ReplaceRows(
            screen,
            MapLeaderboardModel.CreateRows(
                ScoreExchange.CurrentRanking,
                SwordArtText.LocalPlayerSuffix));
    }

    private static void ReplaceRows(NMapScreen screen, IReadOnlyList<string> rowTexts)
    {
        var rows = screen.GetNodeOrNull<VBoxContainer>($"{PanelName}/{RowsPath}");
        if (rows == null)
        {
            return;
        }

        foreach (var child in rows.GetChildren())
        {
            rows.RemoveChild(child);
            child.QueueFree();
        }

        foreach (var text in rowTexts)
        {
            var label = new Label
            {
                Text = text,
                ClipText = true,
            };
            label.AddThemeFontSizeOverride("font_size", 20);
            rows.AddChildSafely(label);
        }
    }

    private static void OnRankingChanged()
    {
        if (!_isMultiplayerMode)
        {
            return;
        }

        var activeScreen = _activeScreen;
        if (activeScreen == null)
        {
            return;
        }

        Callable.From(() =>
        {
            if (!_isMultiplayerMode ||
                !activeScreen.TryGetTarget(out var screen) ||
                !GodotObject.IsInstanceValid(screen) ||
                !screen.IsOpen)
            {
                return;
            }

            RenderMultiplayer(screen);
        }).CallDeferred();
    }
}