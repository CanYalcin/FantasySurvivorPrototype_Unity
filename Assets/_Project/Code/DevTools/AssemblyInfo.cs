using UnityEngine.Scripting;

// No other assembly references Game.DevTools (Runtime never references DevTools; TECHNICAL_DESIGN.md, Section 15).
// This tells the Unity linker to process the assembly anyway, so its [RuntimeInitializeOnLoadMethod]
// entry points are kept in player builds where GAME_DEVTOOLS is defined.
[assembly: AlwaysLinkAssembly]
