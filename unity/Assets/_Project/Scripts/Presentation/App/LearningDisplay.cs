using System.Text;
using System.Text.RegularExpressions;

namespace DaoTriThuc.Presentation.App
{
    public static class LearningDisplay
    {
        public static string ResultTitle(string outcome) => outcome switch
        {
            "won" => "Chiến thắng!",
            "lost" => "Trận này chưa thắng",
            "locked" => "Contest đã đóng",
            _ => "Kết quả lượt chơi"
        };

        // Tokenize source before adding tags. Keep user text literal even inside strings and comments.
        static readonly Regex Tokens = new Regex(
            @"(?<str>'(?:\\.|[^'\\])*'|""(?:\\.|[^""\\])*"")|(?<comment>#.*)|" +
            @"(?<keyword>\b(?:False|None|True|and|as|assert|async|await|break|class|continue|def|del|elif|else|except|finally|for|from|global|if|import|in|is|lambda|nonlocal|not|or|pass|raise|return|try|while|with|yield)\b)|" +
            @"(?<builtin>\b(?:print|range|input|int|float|str|len|sum|list|bool)\b)|" +
            @"(?<number>(?:\b\d+(?:\.\d+)?|\.\d+)(?:[eE][+-]?\d+)?\b)|<");

        public static string Python(string source)
        {
            if (string.IsNullOrEmpty(source)) return "";
            var lines = source.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            var result = new StringBuilder();
            for (int i = 0; i < lines.Length; i++)
            {
                if (i > 0) result.Append('\n');
                result.Append("<color=#8A97B8>").Append((i + 1).ToString().PadLeft(lines.Length.ToString().Length))
                    .Append("</color>  ");
                result.Append(Tokens.Replace(lines[i], token =>
                {
                    string text = token.Value.Replace("<", "<noparse><</noparse>");
                    if (token.Value == "<") return text;
                    string color = token.Groups["str"].Success ? "C3E88D" :
                        token.Groups["comment"].Success ? "8A97B8" :
                        token.Groups["keyword"].Success ? "C792EA" :
                        token.Groups["builtin"].Success ? "E0A8FF" : "F78C6C";
                    return $"<color=#{color}>{text}</color>";
                }));
            }
            return result.ToString();
        }
    }
}
