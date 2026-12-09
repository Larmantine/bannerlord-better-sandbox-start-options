using System.Collections.Generic;

namespace SandboxStartCustomization.Core
{
    /// <summary>How the shell turns a text argument into text.</summary>
    public enum TextArgKind
    {
        /// <summary>A name read from the game, such as a hero, settlement or clan name.</summary>
        Literal,

        /// <summary>A whole number.</summary>
        Number,

        /// <summary>The display name of a catalogue option, given by option id.</summary>
        OptionName,
    }

    /// <summary>One variable of a text line, for example TIER = 5.</summary>
    public sealed class TextArg
    {
        private TextArg(string name, TextArgKind kind, string text, int number)
        {
            Name = name;
            Kind = kind;
            Text = text;
            Number = number;
        }

        /// <summary>The variable name in the text, without braces.</summary>
        public string Name { get; }

        public TextArgKind Kind { get; }

        /// <summary>The literal text, or the option id for <see cref="TextArgKind.OptionName"/>.</summary>
        public string Text { get; }

        public int Number { get; }

        public static TextArg Literal(string name, string text)
        {
            return new TextArg(name, TextArgKind.Literal, text ?? string.Empty, 0);
        }

        public static TextArg Of(string name, int number)
        {
            return new TextArg(name, TextArgKind.Number, null, number);
        }

        public static TextArg OptionName(string name, string optionId)
        {
            return new TextArg(name, TextArgKind.OptionName, optionId, 0);
        }

        public override string ToString()
        {
            return Kind == TextArgKind.Number ? Name + "=" + Number : Name + "=" + Text;
        }
    }

    /// <summary>A text id from <see cref="TextIds"/> with its variables. The shell renders it with the game's texts.</summary>
    public sealed class TextLine
    {
        public TextLine(string id, params TextArg[] args)
        {
            Id = id;
            Args = args ?? new TextArg[0];
        }

        public string Id { get; }

        public IReadOnlyList<TextArg> Args { get; }

        /// <summary>The argument with this name, or null.</summary>
        public TextArg Arg(string name)
        {
            foreach (TextArg arg in Args)
            {
                if (arg.Name == name)
                {
                    return arg;
                }
            }

            return null;
        }

        public override string ToString()
        {
            return Args.Count == 0 ? Id : Id + "(" + string.Join(", ", Args) + ")";
        }
    }
}
