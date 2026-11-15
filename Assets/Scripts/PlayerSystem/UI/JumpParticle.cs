using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class JumpParticle : MonoBehaviour
{
    [HideInInspector] public float lifeTime;
    [HideInInspector] public float travelDis;
    [SerializeField] float travelDisBase;
    [SerializeField] float growSize;
    [SerializeField] AnimationCurve alphaCurve;
    private Tween scale, move, fade;
    private RectTransform trans;
    private Image image;
    private void Start()
    {
        trans = GetComponent<RectTransform>();
        image = GetComponent<Image>();
        Invoke(nameof(particleStart), 0.01f);
    }

    private void particleStart()
    {
        //do particle change
        Vector3 fScale = trans.localScale * growSize;
        if (!float.IsNaN(fScale.x))
            scale = trans.DOScale(fScale, lifeTime);
            
        Vector3 fPos = transform.position + Vector3.up * travelDisBase * travelDis;
        if (!float.IsNaN(fPos.x))
            move = trans.DOMove(fPos, lifeTime);

        fade = DOTween.To(() => image.color, x => image.color = x, new Color(image.color.r, image.color.g, image.color.b, 1), lifeTime).SetLink(gameObject).SetEase(alphaCurve);
    }

    private void OnDestroy()
    {
        scale.Kill();
        move.Kill();
        fade.Kill();
    }
}
