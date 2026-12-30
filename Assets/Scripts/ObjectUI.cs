using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

[RequireComponent(typeof(Canvas))]
public class HPBarBillboard : MonoBehaviour
{
    [Header("Camera")]
    [SerializeField] private Camera cam;

    [Header("Scaling")]
    [SerializeField] private float worldScale = 0.01f;      // bar scale at referenceDistance
    [SerializeField] private float referenceDistance = 10f;
    [Tooltip("1 = same size on screen at any distance, 0 = normal perspective")]
    [SerializeField, Range(0f, 1f)] private float distanceCompensation = 1f;

    [Header("Rendering")]
    [SerializeField] private bool alwaysOnTop = true;
    [SerializeField] private int sortingOrder = 100;

    private static Material onTopMaterial; // shared by all HP bars
    private Canvas canvas;
    private Transform target;
    private Vector3 offset;

    private void Awake()
    {
        canvas = GetComponent<Canvas>();
        if (cam == null) cam = Camera.main;

        if (alwaysOnTop) DrawOnTop();
    }

    private void Start()
    {
        target = transform.parent;
        if (target == null)
        {
            Debug.LogWarning("HPBarBillboard needs a parent to follow.", this);
            enabled = false;
            return;
        }

        // Detach so the item's scale and rotation can't affect the bar
        offset = transform.position - target.position;
        transform.SetParent(null, true);
    }

    private void LateUpdate()
    {
        // The item was destroyed, so remove its bar too
        if (target == null)
        {
            Destroy(gameObject);
            return;
        }

        canvas.enabled = target.gameObject.activeInHierarchy;
        if (cam == null) return;

        transform.position = target.position + offset;
        transform.rotation = cam.transform.rotation;

        float distance = Vector3.Dot(
            transform.position - cam.transform.position,
            cam.transform.forward);
        distance = Mathf.Max(distance, 0.01f);

        float multiplier = Mathf.Pow(
            distance / referenceDistance, distanceCompensation);

        transform.localScale = Vector3.one * (worldScale * multiplier);
    }

    private void DrawOnTop()
    {
        // Above other world-space UI and sprites
        canvas.sortingOrder = sortingOrder;

        // Above 3D objects
        if (onTopMaterial == null)
        {
            onTopMaterial = new Material(Graphic.defaultGraphicMaterial);
            onTopMaterial.SetInt("unity_GUIZTestMode", (int)CompareFunction.Always);
        }

        foreach (Image image in GetComponentsInChildren<Image>(true))
            image.material = onTopMaterial;
    }
}