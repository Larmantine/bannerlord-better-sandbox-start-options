using System.Collections.Generic;

namespace SandboxStartCustomization.Core
{
    /// <summary>
    /// The lines of the "Your start" popup: what was applied and every shortfall (invariant 5).
    /// Core code adds lines; the campaign shell renders them once, on the first map tick.
    /// </summary>
    public sealed class StartReport
    {
        private readonly List<TextLine> _lines = new List<TextLine>();

        public IReadOnlyList<TextLine> Lines => _lines;

        public bool IsEmpty => _lines.Count == 0;

        public void Add(string textId, params TextArg[] args)
        {
            _lines.Add(new TextLine(textId, args));
        }
    }
}
