using System;
using System.Drawing;

namespace WindowPet {
    // Desktop hover buttons intentionally removed in v0.1; controls live in right-click & Workbench.
    internal sealed class QuickActions {
        internal bool Visible { get { return false; } }
        internal int Hot { get { return -1; } }
        internal void Hide() {}
        internal int Hit(Point p) { return -1; }
        internal void Draw(Graphics g) {}
    }

    internal sealed partial class Pet {
        readonly QuickActions actions=new QuickActions();
        int pressedButton=-1;
        void DismissActions() { pressedButton=-1; }
        bool PollActions() { return false; }
        void RouteAction(int index) {}
    }
}
