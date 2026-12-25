using TMPro;
using UnityEngine;

namespace TheNorth.UI
{
    public class TrainingScoreHUD : MonoBehaviour
    {
        [SerializeField] private TMP_Text _text;

        private void Awake()
        {
            Hide();
        }

        public void Show(string title, int shots, int maxShots,
            int hits, int score, int threshold)
        {
            _text.gameObject.SetActive(true);

            _text.text =
                $"{title}\n\n" +
                $"Попытки: {shots} / {maxShots}\n" +
                $"Попадания: {hits}\n" +
                $"Очки: {score}";
        }

        public void Hide()
        {
            if (_text != null)
                _text.gameObject.SetActive(false);
        }
    }
}