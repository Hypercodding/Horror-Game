using System.Collections.Generic;

namespace HollowLaws.Sim.World
{
    /// <summary>Every link edge of the map under one index (data order), so a snapshot can name the shaft the Echo is in.</summary>
    public sealed partial class WorldMap
    {
        private List<LinkEdge>? _allEdges;

        public IReadOnlyList<LinkEdge> AllLinkEdges
        {
            get
            {
                if (_allEdges != null) return _allEdges;
                _allEdges = new List<LinkEdge>();
                foreach (var l in _links) _allEdges.AddRange(l.Edges);
                return _allEdges;
            }
        }

        /// <summary>The edge's index in <see cref="AllLinkEdges"/>, or -1 (null or not of this map).</summary>
        public int EdgeIndex(LinkEdge? e) => e == null ? -1 : ((List<LinkEdge>)AllLinkEdges).IndexOf(e);

        public LinkEdge? EdgeAt(int index) => index >= 0 && index < AllLinkEdges.Count ? AllLinkEdges[index] : null;
    }
}
