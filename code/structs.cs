namespace LangTest
{
    public interface ICopyable<T>
    {
        public abstract T Copy();
    }

    public enum 品詞 : byte
    {
        無効 = 0,

        名詞 = 1,
        動詞 = 2,
        形容詞,
        副詞,
        強調詞 = 5,
        接続詞,
        形容動詞, // 複数の品詞の働きが考えられる
        名動詞, // 名詞（動詞／用言の働き）
        名副詞, // 副詞の働きをする名詞（省略への対処）
        助詞,
        助動詞, // 助詞（動詞-動詞の場合に限定）

        間投詞,
        記号,

        不明,

        形式動詞,

        数詞,
        数単位,
        数記号,

        /// <summary><see cref="品詞.動詞"/><see cref="品詞.名動詞"/><see cref="品詞.形容動詞"/><see cref="品詞.形式動詞"/>｜<see cref="RuleArge"/>用</summary>
        動詞総合,
    }

    public struct 単語
    {
        public 品詞 Kind => (after is 品詞.不明) ? before : after;

        /// <summary>type, 前品詞</summary>
        public 品詞 before;

        /// <summary>behave, 後品詞</summary>
        public 品詞 after = 品詞.不明;

        public 単語(品詞 h)
        {
            before = h;
        }

        public override string ToString()
        {
            return $"({before}, {after})";
        }

        public override bool Equals(object? obj)
        {
            if (obj is 単語 a) return a == this;
            return false;
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(before, after);
        }

        public static bool operator ==(単語 a, 単語 b)
        {
            return (a.before == b.before) && (a.after == b.after);
        }

        public static bool operator !=(単語 a, 単語 b)
        {
            return !((a.before == b.before) && (a.after == b.after));
        }
    }

    /// <summary>修飾方向</summary>
    [Flags]
    public enum ModificationDirect : byte
    {
        なし = 0,

        前置連用修飾 = 0b0001,
        後置連用修飾 = 0b0010,
        前置連体修飾 = 0b0100,
        後置連体修飾 = 0b1000,

        前置修飾 = 前置連用修飾 | 前置連体修飾,
        後置修飾 = 後置連用修飾 | 後置連体修飾,

        倒置修飾 = 0b10000,
    }

    /// <summary>付属方向</summary>
    [Flags]
    public enum ConnectedDirect : byte
    {
        なし = 0,

        前置付属 = 0b0001,
        後置付属 = 0b0010,
    }
}
