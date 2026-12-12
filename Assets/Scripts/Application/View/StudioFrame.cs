using AfterFiring.Domain;

namespace AfterFiring.Application
{
    public readonly struct StudioFrame
    {
        public StudioFrame(StudioSession session, StudioProfile profile, float heat, int undoCount)
        {
            Profile = profile;
            Catalogue = session.Catalogue;
            Table = session.Table;
            IsMixedOrder = session.IsMixedOrder;
            FeaturedTechnique = session.FeaturedTechnique;
            AlbumPage = session.AlbumPage;
            SelectedSet = session.SelectedSet;
            Cue = session.Cue;
            TouchSequence = session.TouchSequence;
            EffectsPreview = session.EffectsPreview;
            Order = session.Order;
            Phase = session.Phase;
            Panel = session.Panel;
            GlazeIndex = session.GlazeIndex;
            Tool = session.Tool;
            Tip = session.Tip;
            StrokeSize = session.GetBrushSize();
            Spin01 = session.Spin01;
            Heat01 = heat;
            Result = session.CurrentResult;
            IsPainted = session.Coating.IsPainted();
            IsFree = session.IsFree;
            IsGuideVisible = session.IsGuideVisible;
            IsUndoAvailable = undoCount > 0;
            Reward = session.Reward;
            Wish = session.Wish;
            WishBonus = session.WishBonus;
            Strokes = session.Record;
            FillsLeft = session.GetFillsLeft();
            Coverage = session.Coverage;
            IsPaused = Panel != StudioPanel.None;
            IsRussian = profile.IsRussian;
        }

        public SetCatalogue Catalogue { get; }
        public bool IsMixedOrder { get; }
        public DishTechnique FeaturedTechnique { get; }
        public TableSession Table { get; }
        public int AlbumPage { get; }
        public int SelectedSet { get; }
        public TouchCue Cue { get; }
        public int TouchSequence { get; }
        public int EffectsPreview { get; }
        public StudioProfile Profile { get; }
        public GlazeOrder Order { get; }
        public StudioPhase Phase { get; }
        public StudioPanel Panel { get; }
        public int GlazeIndex { get; }
        public PaintTool Tool { get; }
        public BrushTip Tip { get; }
        public BrushSize StrokeSize { get; }
        public float Spin01 { get; }
        public float Heat01 { get; }
        public GlazeResult Result { get; }
        public int Reward { get; }
        public OrderWish Wish { get; }
        public int WishBonus { get; }
        public StrokeRecord Strokes { get; }
        public int FillsLeft { get; }
        public PigmentCoverage Coverage { get; }
        public bool IsPainted { get; }
        public bool IsGuideVisible { get; }
        public bool IsFree { get; }
        public bool IsUndoAvailable { get; }
        public bool IsPaused { get; }
        public bool IsRussian { get; }
    }
}
