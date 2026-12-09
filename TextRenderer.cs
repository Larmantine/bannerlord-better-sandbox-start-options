using System.Globalization;
using SandboxStartCustomization.Core;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;

namespace SandboxStartCustomization
{
    /// <summary>
    /// Turns Core text lines into game text. Uses the global text manager, which works on the main menu
    /// (the start options screen) and in a campaign alike (facts section 4).
    /// </summary>
    internal static class TextRenderer
    {
        private const string OptionNameTextId = "str_campaign_starting_options_name";

        public static TextObject Render(TextLine line)
        {
            TextObject text = Find(line.Id);
            foreach (TextArg arg in line.Args)
            {
                switch (arg.Kind)
                {
                    case TextArgKind.Number:
                        text.SetTextVariable(arg.Name, arg.Number.ToString("N0", CultureInfo.CurrentCulture));
                        break;
                    case TextArgKind.OptionName:
                        text.SetTextVariable(arg.Name, Find(OptionNameTextId, arg.Text));
                        break;
                    default:
                        text.SetTextVariable(arg.Name, arg.Text);
                        break;
                }
            }

            return text;
        }

        /// <summary>A private copy of the text, so setting variables never changes a text the game shares.</summary>
        public static TextObject Find(string id, string variation = null)
        {
            return Module.CurrentModule.GlobalTextManager.FindText(id, variation).CopyTextObject();
        }
    }
}
