using UnityEngine;
using UnityEngine.UI;

// Combat and targeting keep their serialized Image references. The frame material
// renders both reservoirs under its glass, including their empty portions.
public sealed class BaseDomeGauge : Image
{
    [SerializeField] private bool mana;
    public bool IsMana => mana;

    protected override void OnPopulateMesh(VertexHelper mesh) => mesh.Clear();
}
