#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MergeConflict.EditorTools
{
    public static class CreateSampleLevels
    {
        private static readonly Color Green = new Color(0.22f, 1f, 0.08f);
        private static readonly Color Cyan = new Color(0f, 0.9f, 1f);

        // ------------------------------------------------------------------
        // NIVEL 3: cherry-pick para principiantes (1 archivo, 2 conflictos en orden)
        // ------------------------------------------------------------------
        [MenuItem("MergeConflict/Create Sample Level 3 (Cherry-pick)")]
        public static void CreateLevel3()
        {
            var lvl = ScriptableObject.CreateInstance<LevelData>();
            lvl.levelId = "lvl3_cherrypick";
            lvl.levelName = "Nivel 3 - Cherry-pick";
            lvl.operation = GitOperation.CherryPick;
            lvl.branchCurrent = "main";
            lvl.branchIncoming = "feature/pagos";
            lvl.maxIntegrity = 3;
            lvl.freeHints = false;
            lvl.preSteps.Add("git log --oneline --graph --all");
            lvl.preSteps.Add("git cherry-pick e4f5a6b f7a8b9c");
            lvl.tutorialLines.Add("// cherry-pick copia commits puntuales de otra rama a main.");
            lvl.tutorialLines.Add("// Git los aplica en orden: resuelve el 1o para desbloquear el 2o.");
            lvl.tutorialLines.Add("// El nodo gris en el grafo aparecera al resolver el primero.");

            var file = new FileConflict { fileName = "Pagos.cs" };
            file.conflicts.Add(new ConflictBlock
            {
                id = "lvl3_iva",
                currentCode = "float iva = 0.16f; // tarifa antigua",
                incomingCode = "float iva = 0.19f; // tarifa actualizada",
                correctResolution = Resolution.AcceptIncoming,
                hint = "El commit elegido actualiza el IVA a 0.19f."
            });
            file.conflicts.Add(new ConflictBlock
            {
                id = "lvl3_carrito",
                currentCode = "if (carrito == null) return 0;",
                incomingCode = "if (carrito.Count == 0) return 0;",
                correctResolution = Resolution.ManualMerge,
                requiredTokens = { "carrito == null", "carrito.Count == 0" },
                dependsOn = { "lvl3_iva" },
                hint = "Necesitas ambas comprobaciones: que no sea null y que no este vacio."
            });
            lvl.files.Add(file);

            var g = new CommitGraphData();
            g.branches.Add(new BranchInfo { name = "main", lane = 0, color = Green });
            g.branches.Add(new BranchInfo { name = "feature/pagos", lane = 1, color = Cyan });

            g.commits.Add(new CommitNode { id = "a1b2c3d", message = "iniciar proyecto", branch = "main", column = 0, lane = 0 });
            g.commits.Add(new CommitNode { id = "b2c3d4e", message = "modelo carrito", branch = "main", column = 1, lane = 0, parents = { "a1b2c3d" } });
            g.commits.Add(new CommitNode { id = "c3d4e5f", message = "fix typo README", branch = "main", column = 2, lane = 0, parents = { "b2c3d4e" }, isHead = true });

            g.commits.Add(new CommitNode { id = "d4e5f6a", message = "base pagos", branch = "feature/pagos", column = 2, lane = 1, parents = { "b2c3d4e" } });
            g.commits.Add(new CommitNode { id = "e4f5a6b", message = "actualizar iva", branch = "feature/pagos", column = 3, lane = 1, parents = { "d4e5f6a" } });
            g.commits.Add(new CommitNode { id = "f7a8b9c", message = "validar carrito vacio", branch = "feature/pagos", column = 4, lane = 1, parents = { "e4f5a6b" } });

            g.commits.Add(new CommitNode { id = "9a8b7c6", message = "actualizar iva", branch = "main", column = 3, lane = 0, parents = { "c3d4e5f" }, conflictIds = { "lvl3_iva" } });
            g.commits.Add(new CommitNode { id = "1d2e3f4", message = "validar carrito vacio", branch = "main", column = 4, lane = 0, parents = { "9a8b7c6" }, conflictIds = { "lvl3_carrito" }, revealAfter = "lvl3_iva" });
            lvl.graph = g;

            Save(lvl, "Level03_CherryPick");
        }

        // ------------------------------------------------------------------
        // NIVEL 4: historial divergente para principiantes (3 archivos, 3 conflictos encadenados)
        // ------------------------------------------------------------------
        [MenuItem("MergeConflict/Create Sample Level 4 (Divergent History)")]
        public static void CreateLevel4()
        {
            var lvl = ScriptableObject.CreateInstance<LevelData>();
            lvl.levelId = "lvl4_divergent";
            lvl.levelName = "Nivel 4 - Historial Divergente";
            lvl.operation = GitOperation.DivergentMerge;
            lvl.branchCurrent = "main";
            lvl.branchIncoming = "feature/inventario";
            lvl.maxIntegrity = 3;
            lvl.freeHints = false;
            lvl.preSteps.Add("git log --oneline --graph --all");
            lvl.preSteps.Add("git merge-base main feature/inventario   # b2c3d4e");
            lvl.tutorialLines.Add("// Historial divergente: ambas ramas salieron de un punto comun.");
            lvl.tutorialLines.Add("// En main se renombro Player -> Hero; feature aun usa Player.");
            lvl.tutorialLines.Add("// En MERGE MANUAL, borra la linea vieja con \"Player\".");

            // 1) main renombró Player -> Hero. Hay que conservar el nombre nuevo.
            var personaje = new FileConflict { fileName = "Personaje.cs" };
            personaje.conflicts.Add(new ConflictBlock
            {
                id = "lvl4_nombre",
                currentCode = "string clasePersonaje = \"Hero\"; // renombrado en main",
                incomingCode = "string clasePersonaje = \"Player\"; // nombre antiguo",
                correctResolution = Resolution.AcceptCurrent,
                hint = "main renombro Player a Hero. Conserva el nombre nuevo."
            });

            // 2) La feature añade espacios pero usando el nombre viejo. Fusiona ambos cambios.
            var mochila = new FileConflict { fileName = "Mochila.cs" };
            mochila.conflicts.Add(new ConflictBlock
            {
                id = "lvl4_mochila",
                currentCode = "Hero dueno;",
                incomingCode = "Player dueno; // borrar nombre viejo\nint espacios = 20;",
                correctResolution = Resolution.ManualMerge,
                requiredTokens = { "Hero dueno;", "espacios = 20;" },
                forbiddenTokens = { "<<<<<<<", "=======", ">>>>>>>", "Player" },
                dependsOn = { "lvl4_nombre" },
                hint = "Borra \"Player dueno;\" y deja solo \"Hero dueno;\" junto con \"int espacios = 20;\"."
            });

            // 3) La prueba de la feature tiene el valor viejo de vida.
            var pruebas = new FileConflict { fileName = "Pruebas.cs" };
            pruebas.conflicts.Add(new ConflictBlock
            {
                id = "lvl4_pruebas",
                currentCode = "int vidaEsperada = 120; // buff reciente en main",
                incomingCode = "int vidaEsperada = 100; // valor viejo antes del buff",
                correctResolution = Resolution.AcceptCurrent,
                dependsOn = { "lvl4_mochila" },
                hint = "feature/inventario salio antes de subir la vida a 120 en main."
            });

            lvl.files.Add(personaje);
            lvl.files.Add(mochila);
            lvl.files.Add(pruebas);

            var g = new CommitGraphData();
            g.branches.Add(new BranchInfo { name = "main", lane = 0, color = Green });
            g.branches.Add(new BranchInfo { name = "feature/inventario", lane = 1, color = Cyan });

            // Ancestro común
            g.commits.Add(new CommitNode { id = "a1b2c3d", message = "iniciar proyecto", branch = "main", column = 0, lane = 0 });
            g.commits.Add(new CommitNode { id = "b2c3d4e", message = "modelo Player", branch = "main", column = 1, lane = 0, parents = { "a1b2c3d" } });

            // main avanza
            g.commits.Add(new CommitNode { id = "c3d4e5f", message = "renombrar Player -> Hero", branch = "main", column = 2, lane = 0, parents = { "b2c3d4e" } });
            g.commits.Add(new CommitNode { id = "d4e5f6a", message = "buff vida Hero 120", branch = "main", column = 3, lane = 0, parents = { "c3d4e5f" }, isHead = true });

            // feature avanza por su lado
            g.commits.Add(new CommitNode { id = "e5f6a7b", message = "crear mochila", branch = "feature/inventario", column = 2, lane = 1, parents = { "b2c3d4e" } });
            g.commits.Add(new CommitNode { id = "f6a7b8c", message = "agregar 20 espacios", branch = "feature/inventario", column = 3, lane = 1, parents = { "e5f6a7b" } });
            g.commits.Add(new CommitNode { id = "a7b8c9d", message = "pruebas inventario", branch = "feature/inventario", column = 4, lane = 1, parents = { "f6a7b8c" } });

            // Commit de merge con dos padres: parpadea hasta resolver los 3 conflictos
            g.commits.Add(new CommitNode
            {
                id = "9f8e7d6", message = "Merge feature/inventario", branch = "main", column = 5, lane = 0,
                parents = { "d4e5f6a", "a7b8c9d" },
                conflictIds = { "lvl4_nombre", "lvl4_mochila", "lvl4_pruebas" }
            });
            lvl.graph = g;

            Save(lvl, "Level04_DivergentHistory");
        }

        private static void Save(LevelData lvl, string fileName)
        {
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "MergeConflict/Levels"));
            string path = AssetDatabase.GenerateUniqueAssetPath($"Assets/MergeConflict/Levels/{fileName}.asset");
            AssetDatabase.CreateAsset(lvl, path);
            AssetDatabase.SaveAssets();
            Selection.activeObject = lvl;
            EditorGUIUtility.PingObject(lvl);
            Debug.Log($"Nivel de ejemplo creado en {path}");
        }
    }
}
#endif
