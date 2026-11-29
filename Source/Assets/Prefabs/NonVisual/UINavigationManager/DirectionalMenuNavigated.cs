using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    public class DirectionalMenuNavigated : MonoBehaviour
    {
        public ButtonNavigated up;
        public ButtonNavigated down;
        public ButtonNavigated left;
        public ButtonNavigated right;



        public virtual void Up()
        {
            if (up == null || !up.ButtonController.ButtonExposed.interactable) return;

            up.ButtonController.ButtonExposed.onClick?.Invoke();
        }

        public virtual void Down()
        {
            if (down == null || !down.ButtonController.ButtonExposed.interactable) return;

            down.ButtonController.ButtonExposed.onClick?.Invoke();
        }

        public virtual void Left()
        {
            if (left == null || !left.ButtonController.ButtonExposed.interactable) return;

            left.ButtonController.ButtonExposed.onClick?.Invoke();
        }

        public virtual void Right()
        {
            if (right == null || !right.ButtonController.ButtonExposed.interactable) return;

            right.ButtonController.ButtonExposed.onClick?.Invoke();
        }
    }
}