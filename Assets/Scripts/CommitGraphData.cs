using System;
using System.Collections.Generic;
using UnityEngine;

namespace MergeConflict
{
    [Serializable]
    public class BranchInfo
    {
        public string name = "main";
        public int lane = 0;   // fila vertical donde se dibuja la rama
        public Color color = new Color(0.22f, 1f, 0.08f);
    }

    [Serializable]
    public class CommitNode
    {
        public string id = "a1b2c3d";           // hash corto (único)
        public string message = "commit message";
        public string branch = "main";           // debe coincidir con un BranchInfo.name
        public int column = 0;                   // posición horizontal (tiempo)
        public int lane = 0;                     // posición vertical (rama)
        public List<string> parents = new List<string>();
        public bool isHead = false;

        // IDs de ConflictBlock asociados. El nodo parpadea en rojo hasta resolverlos todos.
        public List<string> conflictIds = new List<string>();

        // Nodo "fantasma" (commit que aún no existe, p. ej. el resultado de un cherry-pick o rebase):
        // se ve tenue hasta que se resuelva este conflicto.
        public string revealAfter = "";

        // Commit original que desaparece al terminar un rebase
        public bool orphanedOnWin = false;
    }

    [Serializable]
    public class CommitGraphData
    {
        public List<BranchInfo> branches = new List<BranchInfo>();
        public List<CommitNode> commits = new List<CommitNode>();
        public bool HasContent => commits != null && commits.Count > 0;
    }
}
