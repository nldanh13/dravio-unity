using UnityEngine;

namespace Dravio
{
    // Use the ground-contact pivot, not the visual center. Only applied on the review scene.
    [ExecuteAlways,RequireComponent(typeof(SpriteRenderer))]
    public sealed class Hybrid25DSorting:MonoBehaviour
    {
        SpriteRenderer sprite;
        void LateUpdate()
        {
            if(sprite==null)sprite=GetComponent<SpriteRenderer>();
            if(sprite!=null)sprite.sortingOrder=Mathf.Clamp(-Mathf.RoundToInt(transform.position.y*100f),-29999,29999);
        }
    }
}
