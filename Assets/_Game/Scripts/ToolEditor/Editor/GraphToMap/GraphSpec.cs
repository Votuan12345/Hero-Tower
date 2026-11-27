using System.Collections.Generic;
using System.Linq;
using HeroTower.Editor.LevelGenerator;
using HeroTower.Shared;
using UnityEngine;

namespace HeroTower.Editor.GraphToMap
{
    public sealed class SpecNode
    {
        public string Label;
        public GenEntityKind Kind;
        public bool IsStart;
        public int Value;
        public Vector2? Diagram;
        public bool Pinned;
        public int? ForcedFloor;
        public int Line;

        public bool IsGoalKind => Kind is GenEntityKind.Boss or GenEntityKind.EndRoom or GenEntityKind.Princess;
        public bool IsCombat => Kind is GenEntityKind.Enemy or GenEntityKind.Range or GenEntityKind.Bomber or GenEntityKind.Boss;
    }

    public sealed class GraphSpec
    {
        public int Level;
        public int Theme = 1;
        public EnemyTheme? Enemy;
        public int StartPower = 100;
        public int? Floors;
        public List<SpecNode> Nodes = new();
        public List<(string a, string b)> Edges = new();
        public string GoalLabel;

        public SpecNode Node(string label) => Nodes.FirstOrDefault(n => n.Label == label);

        public IEnumerable<string> Neighbors(string label) =>
            Edges.Where(e => e.a == label || e.b == label).Select(e => e.a == label ? e.b : e.a);

        public SpecNode Start => Nodes.FirstOrDefault(n => n.IsStart);

        public SpecNode Goal => GoalLabel != null ? Node(GoalLabel) : null;
    }

    public sealed class ParseResult
    {
        public GraphSpec Spec;
        public List<string> Errors = new();
        public List<string> Warnings = new();
        public bool Ok => Errors.Count == 0;
    }
}
