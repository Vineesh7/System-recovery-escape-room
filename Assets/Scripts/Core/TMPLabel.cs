using UnityEngine;
using TMPro;

/// <summary>
/// Stores label text as plain serialized fields and applies them to the
/// sibling TextMeshPro component in Awake().
///
/// Needed because TMP text properties set from an EditorWindow script are
/// not reliably flushed into Unity's Play-mode scene snapshot, causing every
/// TMP object to render a placeholder "T" instead of its intended text.
/// </summary>
[RequireComponent(typeof(TextMeshPro))]
public class TMPLabel : MonoBehaviour
{
    public string content;
    public float  size = 0.8f;
    public Color  col  = Color.white;

    void Awake()
    {
        var tmp  = GetComponent<TextMeshPro>();
        tmp.text     = content;
        tmp.fontSize = size;
        tmp.color    = col;
    }
}
