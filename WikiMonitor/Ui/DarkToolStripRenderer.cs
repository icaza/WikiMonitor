namespace WikiMonitor.Ui;

/// <summary>Dark rendering for the menu, tool bar, status bar and context menu.</summary>
internal sealed class DarkToolStripRenderer : ToolStripProfessionalRenderer
{
    private static readonly Color Ink = Color.FromArgb(238, 242, 247);
    private static readonly Color Disabled = Color.FromArgb(95, 107, 123);

    public DarkToolStripRenderer() : base(new DarkColorTable()) => RoundedEdges = false;

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        // Status labels keep their own colour (stream state, recording indicator).
        e.TextColor = !e.Item!.Enabled ? Disabled : e.Item is ToolStripStatusLabel ? e.Item.ForeColor : Ink;
        base.OnRenderItemText(e);
    }

    protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
    {
        e.ArrowColor = Ink;
        base.OnRenderArrow(e);
    }

    private sealed class DarkColorTable : ProfessionalColorTable
    {
        private static readonly Color Back = Color.FromArgb(12, 16, 22);
        private static readonly Color Panel = Color.FromArgb(20, 26, 34);
        private static readonly Color Hover = Color.FromArgb(34, 45, 60);
        private static readonly Color Checked = Color.FromArgb(29, 58, 94);
        private static readonly Color Line = Color.FromArgb(42, 52, 66);

        public override Color MenuStripGradientBegin => Back;
        public override Color MenuStripGradientEnd => Back;
        public override Color ToolStripGradientBegin => Panel;
        public override Color ToolStripGradientMiddle => Panel;
        public override Color ToolStripGradientEnd => Panel;
        public override Color ToolStripBorder => Line;
        public override Color ToolStripDropDownBackground => Panel;
        public override Color ImageMarginGradientBegin => Panel;
        public override Color ImageMarginGradientMiddle => Panel;
        public override Color ImageMarginGradientEnd => Panel;
        public override Color StatusStripGradientBegin => Back;
        public override Color StatusStripGradientEnd => Back;
        public override Color MenuBorder => Line;
        public override Color MenuItemBorder => Line;
        public override Color MenuItemSelected => Hover;
        public override Color MenuItemSelectedGradientBegin => Hover;
        public override Color MenuItemSelectedGradientEnd => Hover;
        public override Color MenuItemPressedGradientBegin => Panel;
        public override Color MenuItemPressedGradientMiddle => Panel;
        public override Color MenuItemPressedGradientEnd => Panel;
        public override Color ButtonSelectedBorder => Line;
        public override Color ButtonSelectedGradientBegin => Hover;
        public override Color ButtonSelectedGradientMiddle => Hover;
        public override Color ButtonSelectedGradientEnd => Hover;
        public override Color ButtonPressedGradientBegin => Checked;
        public override Color ButtonPressedGradientMiddle => Checked;
        public override Color ButtonPressedGradientEnd => Checked;
        public override Color ButtonCheckedGradientBegin => Checked;
        public override Color ButtonCheckedGradientMiddle => Checked;
        public override Color ButtonCheckedGradientEnd => Checked;
        public override Color CheckBackground => Checked;
        public override Color CheckSelectedBackground => Checked;
        public override Color CheckPressedBackground => Checked;
        public override Color SeparatorDark => Line;
        public override Color SeparatorLight => Panel;
    }
}
