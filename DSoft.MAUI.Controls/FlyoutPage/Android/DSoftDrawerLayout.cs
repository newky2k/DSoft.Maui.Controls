#if ANDROID && NET11_0_OR_GREATER
using Android.Content;
using Android.Views;
using AndroidX.DrawerLayout.Widget;
using Microsoft.Maui.Platform;

namespace DSoft.Maui.Controls
{
    /// <summary>
    /// The standard MAUI drawer layout with a flyout that can sit on the right, and a "push" presentation where the content
    /// slides along with the flyout instead of staying put underneath it.
    /// </summary>
    internal class DSoftDrawerLayout : MauiDrawerLayout
    {
        private bool _flyoutOnRight;
        private bool _push;

        public DSoftDrawerLayout(Context context) : base(context)
        {
            OnSlide += HandleSlide;
        }

        /// <summary>True when the flyout is on the right edge.</summary>
        public bool FlyoutOnRight
        {
            get => _flyoutOnRight;
            set
            {
                if (_flyoutOnRight == value)
                {
                    return;
                }

                _flyoutOnRight = value;
                ApplySide();
            }
        }

        /// <summary>True when the content slides along with the flyout (push), false when the flyout slides over it (overlay).</summary>
        public bool Push
        {
            get => _push;
            set
            {
                if (_push == value)
                {
                    return;
                }

                _push = value;
                UpdatePush(IsFlyoutOpen ? 1f : 0f);
            }
        }

        protected override void LayoutAsFlyout()
        {
            base.LayoutAsFlyout();
            ApplySide();
        }

        protected override void LayoutSideBySide()
        {
            base.LayoutSideBySide();
            ApplySide();
        }

        /// <summary>Puts the flyout on the requested edge, for both the drawer and the docked (side by side) layout.</summary>
        public void ApplySide()
        {
            var flyout = FlyoutView;
            if (flyout is null)
            {
                return;
            }

            if (flyout.Parent == this && flyout.LayoutParameters is DrawerLayout.LayoutParams drawerParams)
            {
                var gravity = (int)(_flyoutOnRight ? GravityFlags.End : GravityFlags.Start);
                if (drawerParams.Gravity != gravity)
                {
                    drawerParams.Gravity = gravity;
                    flyout.LayoutParameters = drawerParams;
                    RequestLayout();
                }
            }
            else if (flyout.Parent is ViewGroup row && row != this)
            {
                // Docked: the base layout puts the flyout first (left). Move it to the end for the right edge.
                int wanted = _flyoutOnRight ? row.ChildCount - 1 : 0;
                if (row.IndexOfChild(flyout) != wanted)
                {
                    var layoutParams = flyout.LayoutParameters;
                    row.RemoveView(flyout);
                    row.AddView(flyout, wanted, layoutParams);
                }
            }
        }

        private void HandleSlide(float offset) => UpdatePush(offset);

        private void UpdatePush(float offset)
        {
            var content = ContentView;
            var flyout = FlyoutView;
            if (content is null)
            {
                return;
            }

            if (!_push || flyout is null || CurrentBehavior == Microsoft.Maui.FlyoutBehavior.Locked)
            {
                content.TranslationX = 0;
                return;
            }

            content.TranslationX = (_flyoutOnRight ? -1 : 1) * offset * flyout.Width;
        }
    }
}
#endif
