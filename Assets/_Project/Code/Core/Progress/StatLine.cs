namespace Game.Core
{
    /// <summary>One stat row on a level-up card: a localization key for the label and a formatted value.</summary>
    public readonly struct StatLine : System.IEquatable<StatLine>
    {
        public StatLine(string labelKey, string value)
        {
            LabelKey = labelKey;
            Value = value;
        }

        public string LabelKey { get; }
        public string Value { get; }

        public bool Equals(StatLine other) => LabelKey == other.LabelKey && Value == other.Value;
        public override bool Equals(object obj) => obj is StatLine other && Equals(other);
        public override int GetHashCode() => System.HashCode.Combine(LabelKey, Value);
        public override string ToString() => LabelKey + ": " + Value;
    }
}
