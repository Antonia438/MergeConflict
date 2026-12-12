using System;
using System.Collections.Generic;
using UnityEngine;

namespace MergeConflict
{
    public enum Resolution { None, AcceptCurrent, AcceptIncoming, ManualMerge }

    // Tipo de operación de Git que define la mecánica del nivel
    public enum GitOperation { Merge, Rebase, CherryPick, DivergentMerge }

    [Serializable]
    public class ConflictBlock
    {
        public string id = "conflict_1";
        [TextArea(2, 6)] public string currentCode;   // <<<<<<< HEAD
        [TextArea(2, 6)] public string incomingCode;  // >>>>>>> feature
        public Resolution correctResolution;

        // Solo para ManualMerge: fragmentos que el código final DEBE contener
        public List<string> requiredTokens = new List<string>();
        // Fragmentos que NO pueden aparecer (p. ej. marcadores de conflicto)
        public List<string> forbiddenTokens = new List<string> { "<<<<<<<", "=======", ">>>>>>>" };

        [TextArea(1, 3)] public string hint;
        public int damageOnFail = 1;

        // IDs de conflictos que deben resolverse antes (rebase / cherry-pick: orden obligatorio)
        public List<string> dependsOn = new List<string>();
    }

    [Serializable]
    public class FileConflict
    {
        public string fileName = "main.cs";
        public List<ConflictBlock> conflicts = new List<ConflictBlock>();
    }
}
