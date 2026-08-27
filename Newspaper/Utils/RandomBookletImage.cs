using UnityEngine;

namespace Newspaper
{
    [RequireComponent(typeof(Renderer))]
    public class RandomBookletImage : MonoBehaviour
    {
        [SerializeField] private string _texturePropertyName = "_MainTex";
        private Texture2D _appliedTexture;

        private void Awake()
        {
            ApplyRandomImage();
        }

        public void ApplyRandomImage()
        {
            var renderer = GetComponent<Renderer>();
            if (renderer == null)
                return;

            Texture2D tex = RandomImageLoader.GetRandomTexture();
            if (tex == null)
                return;

            Material mat = renderer.material;
            mat.SetTexture(_texturePropertyName, tex);
            _appliedTexture = tex;
        }

        private void OnDestroy()
        {
            if (_appliedTexture != null)
            {
                Destroy(_appliedTexture);
            }
        }
    }
}