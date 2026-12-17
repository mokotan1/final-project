using UnityEngine;
using UnityEngine.UI;

namespace CushionChallenge.UI
{
    // GMS draw_rectangle(..., true) leaves the interior transparent.
    public sealed class GameMakerMenuOutlineImage : Image
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = GetPixelAdjustedRect();
            Add(vh, r.xMin, r.yMax-1, r.width, 1);
            Add(vh, r.xMin, r.yMin, r.width, 1);
            Add(vh, r.xMin, r.yMin+1, 1, r.height-2);
            Add(vh, r.xMax-1, r.yMin+1, 1, r.height-2);
        }
        void Add(VertexHelper vh, float x, float y, float w, float h)
        {
            var i=vh.currentVertCount;
            vh.AddVert(new Vector3(x,y), color, Vector2.zero);
            vh.AddVert(new Vector3(x,y+h), color, Vector2.zero);
            vh.AddVert(new Vector3(x+w,y+h), color, Vector2.zero);
            vh.AddVert(new Vector3(x+w,y), color, Vector2.zero);
            vh.AddTriangle(i,i+1,i+2); vh.AddTriangle(i,i+2,i+3);
        }
    }
}
