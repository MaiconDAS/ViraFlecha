package com.maicondas.viraflecha;

import android.app.NativeActivity;
import android.os.Build;
import android.os.Bundle;
import android.view.*;

public final class GameActivity extends NativeActivity {
    static { System.loadLibrary("viraflecha"); }
    private static native void back();
    private boolean fullscreen = true;
    private long lastPulse;

    @Override protected void onCreate(Bundle state) {
        super.onCreate(state);
        if (Build.VERSION.SDK_INT >= 33) {
            getOnBackInvokedDispatcher().registerOnBackInvokedCallback(0, GameActivity::back);
        }
    }
    @Override public void onBackPressed() { back(); }
    @Override public boolean dispatchKeyEvent(KeyEvent e) {
        if (e.getKeyCode() != KeyEvent.KEYCODE_BACK) return super.dispatchKeyEvent(e);
        if (e.getAction() == KeyEvent.ACTION_UP && !e.isCanceled()) back();
        return true;
    }
    @Override public void onWindowFocusChanged(boolean active) {
        super.onWindowFocusChanged(active);
        if (active) applyBars();
    }
    private void applyBars() {
        if (Build.VERSION.SDK_INT >= 30) {
            WindowInsetsController c = getWindow().getInsetsController();
            if (c == null) return;
            c.setSystemBarsBehavior(WindowInsetsController.BEHAVIOR_SHOW_TRANSIENT_BARS_BY_SWIPE);
            if (fullscreen) c.hide(WindowInsets.Type.systemBars());
            else c.show(WindowInsets.Type.systemBars());
        } else {
            getWindow().getDecorView().setSystemUiVisibility(fullscreen ?
                View.SYSTEM_UI_FLAG_FULLSCREEN | View.SYSTEM_UI_FLAG_HIDE_NAVIGATION |
                View.SYSTEM_UI_FLAG_IMMERSIVE_STICKY : View.SYSTEM_UI_FLAG_VISIBLE);
        }
    }
    // Called by the Rust game thread. Respect the user's system haptics setting.
    public void action(int id) {
        runOnUiThread(() -> {
            if (isFinishing() || isDestroyed()) return;
            if (id == 0) { moveTaskToBack(true); return; }
            if (id == 1 || id == 2) { fullscreen = id == 1; applyBars(); return; }
            long now = android.os.SystemClock.uptimeMillis();
            if (!hasWindowFocus() || (id == 3 && now-lastPulse < 65)) return;
            lastPulse = now;
            int effect = HapticFeedbackConstants.CLOCK_TICK;
            if (id == 4) effect = Build.VERSION.SDK_INT >= 30 ? HapticFeedbackConstants.REJECT : HapticFeedbackConstants.LONG_PRESS;
            if (id == 5) effect = Build.VERSION.SDK_INT >= 30 ? HapticFeedbackConstants.CONFIRM : HapticFeedbackConstants.VIRTUAL_KEY;
            getWindow().getDecorView().performHapticFeedback(effect);
        });
    }
}
