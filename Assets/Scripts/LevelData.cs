using System.Collections.Generic;
using UnityEngine;

namespace MergeConflict
{
    [CreateAssetMenu(menuName = "MergeConflict/Level")]
    public class LevelData : ScriptableObject
    {
        [Tooltip("ID estable para el guardado. Si se deja vacío se usa el nombre del asset (compatible con el progreso existente).")]
        public string levelId = "";
        public string Id => string.IsNullOrEmpty(levelId) ? name : levelId;

        public string levelName = "Nivel 1";
        public GitOperation operation = GitOperation.Merge;
        public string branchCurrent = "main";
        public string branchIncoming = "feature/login";
        public int maxIntegrity = 3;              // fallos permitidos antes de "corrupted"
        public float timeLimitSeconds = 0f;       // 0 = sin límite
        public List<FileConflict> files = new List<FileConflict>();

        // Niveles 3-4: pasos previos (p. ej. "git cherry-pick a1b2c3") mostrados en la terminal
        public List<string> preSteps = new List<string>();

        // Líneas explicativas mostradas en la terminal al iniciar el nivel
        public List<string> tutorialLines = new List<string>();

        // Si es true, pedir pistas en este nivel no descuenta integridad
        public bool freeHints = false;

        // Grafo de commits (opcional, pensado para niveles 3 y 4)
        public CommitGraphData graph = new CommitGraphData();
    }
}
