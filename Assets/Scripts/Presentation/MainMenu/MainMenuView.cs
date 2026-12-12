using AfterFiring.Application;
using UnityEngine;
using UnityEngine.UI;

namespace AfterFiring.Presentation
{
    public class MainMenuView : MenuScreen
    {
        [SerializeField] private Text _title;
        [SerializeField] private Text _begin;
        [SerializeField] private Text _sets;
        [SerializeField] private Text _free;
        [SerializeField] private Text _album;

        public void SetUp(Text title, Text begin, Text sets, Text free, Text album)
        {
            _title = title;
            _begin = begin;
            _sets = sets;
            _free = free;
            _album = album;
        }

        protected override bool IsVisible(StudioFrame frame)
        {
            return frame.Phase == StudioPhase.Cover && frame.Panel == StudioPanel.None;
        }

        protected override void RenderContent(StudioFrame frame)
        {
            _title.text = Copy.Pick("После обжига", "After Firing");
            _begin.text = Copy.Pick("Играть", "Play");
            _sets.text = Copy.Pick("Сервизы", "Dish sets");
            _free.text = Copy.Pick("Свободная роспись", "Free painting");
            _album.text = Copy.Pick("Альбом", "Album");

            if (frame.Profile.AcceptedOrders > 0)
            {
                int number = frame.Profile.AcceptedOrders + 1;
                _begin.text = Copy.Pick($"Заказ {number}", $"Order {number}");
            }
        }
    }
}
