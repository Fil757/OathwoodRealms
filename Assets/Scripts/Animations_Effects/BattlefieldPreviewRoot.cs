#if UNITY_EDITOR
using UnityEngine;

// Outside Editor so Unity can attach it; compiled out of player assemblies.
public sealed class BattlefieldPreviewRoot : MonoBehaviour { }
#endif
