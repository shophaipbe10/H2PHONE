namespace H2.Server.Android.Models.Workflow
{
    public class ElementBounds
    {
        public int X1 { get; set; }
        public int Y1 { get; set; }
        public int X2 { get; set; }
        public int Y2 { get; set; }

        public int CenterX => (X1 + X2) / 2;
        public int CenterY => (Y1 + Y2) / 2;
    }
}