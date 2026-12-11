namespace Game.Runtime
{
    /// <summary>
    /// A skill's visual, created from its definition's view prefab when the skill joins the run
    /// (TECHNICAL_DESIGN.md, Section 7.6).
    /// </summary>
    public interface ISkillView
    {
        void Initialize(SkillInstance skill);
    }
}
