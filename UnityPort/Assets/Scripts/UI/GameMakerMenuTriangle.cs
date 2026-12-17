using UnityEngine;
using UnityEngine.UI;
namespace CushionChallenge.UI
{
    public sealed class GameMakerMenuTriangle : Image
    {
        [SerializeField] Vector2 _a, _b, _c;
        public void Configure(Vector2 a, Vector2 b, Vector2 c) { _a=a; _b=b; _c=c; SetVerticesDirty(); }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            vh.AddVert(new Vector3(_a.x,-_a.y),color,Vector2.zero);
            vh.AddVert(new Vector3(_b.x,-_b.y),color,Vector2.zero);
            vh.AddVert(new Vector3(_c.x,-_c.y),color,Vector2.zero);
            vh.AddTriangle(0,1,2);
        }
    }
}
