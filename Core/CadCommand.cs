namespace NXCadAgent.Core
{
    /// <summary>
    /// Core: CAD Command
    /// Represents a parsed CAD command with parameters
    /// </summary>
    public class CadCommand
    {
        public string CommandType { get; set; }
        
        /// <summary>
        /// Intent property (alias for CommandType) - used by AI parser
        /// </summary>
        public string Intent
        {
            get { return CommandType; }
            set { CommandType = value; }
        }
        
        public double Length { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }
        public double Diameter { get; set; }
        public double Radius { get; set; }
        public double Distance { get; set; }
        public int Count { get; set; }
        public string SketchPlane { get; set; }
        public bool IsValid { get; set; }
        public string ErrorMessage { get; set; }

        public CadCommand()
        {
            IsValid = true;
            SketchPlane = "XY";
            Count = 1;
        }
    }
}
