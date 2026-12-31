package com.maicondas.viraflecha;

import android.app.NativeActivity;
import android.os.Build;
import android.os.Bundle;
import android.view.*;
import android.content.*;
import android.content.pm.*;
import android.net.Uri;
import android.database.*;
import android.os.ParcelFileDescriptor;
import android.provider.*;
import android.widget.Toast;
import java.io.*;
import java.util.Arrays;

public final class GameActivity extends NativeActivity {
    static { System.loadLibrary("viraflecha"); }
    private static native void back();
    private int quality = 1;
    // Request a compatible native refresh rate without switching resolution.
    private void applyRefresh() {
        Display display = getWindowManager().getDefaultDisplay();
        Display.Mode current = display.getMode();
        float highest = current.getRefreshRate(), compatible = Float.MAX_VALUE;
        int target = quality == 0 ? 30 : 60;
        for (Display.Mode mode : display.getSupportedModes()) {
            if (mode.getPhysicalWidth() != current.getPhysicalWidth()
                    || mode.getPhysicalHeight() != current.getPhysicalHeight()) continue;
            float rate = mode.getRefreshRate();
            highest = Math.max(highest, rate);
            int multiple = Math.round(rate / target);
            if (multiple >= 1 && Math.abs(rate - multiple * target) < 0.5f)
                compatible = Math.min(compatible, rate);
        }
        WindowManager.LayoutParams attrs = getWindow().getAttributes();
        float rate = quality == 2 || compatible == Float.MAX_VALUE ? highest : compatible;
        if (attrs.preferredRefreshRate != rate) {
            attrs.preferredRefreshRate = rate;
            getWindow().setAttributes(attrs);
        }
    }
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
        if (active) { applyBars(); applyRefresh(); }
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
    private static final Uri UPDATE = Uri.parse("content://com.maicondas.viraflecha.update/ViraFlecha.apk");
    private static final String MIME = "application/vnd.android.package-archive";
    private static File apk(Context context) { return new File(context.getFilesDir(),"ViraFlecha.apk"); }

    // Narrow read-only grant for exactly one private file.
    public static final class UpdateProvider extends ContentProvider {
        @Override public boolean onCreate() { return true; }
        @Override public String getType(Uri uri) { return UPDATE.equals(uri) ? MIME : null; }
        @Override public ParcelFileDescriptor openFile(Uri uri, String mode) throws FileNotFoundException {
            if (!UPDATE.equals(uri) || !"r".equals(mode)) throw new FileNotFoundException();
            return ParcelFileDescriptor.open(apk(getContext()), ParcelFileDescriptor.MODE_READ_ONLY);
        }
        @Override public Cursor query(Uri uri,String[] cols,String where,String[] args,String order) {
            if (!UPDATE.equals(uri)) return null;
            File f=apk(getContext());
            if (cols==null) cols=new String[]{OpenableColumns.DISPLAY_NAME,OpenableColumns.SIZE};
            MatrixCursor c=new MatrixCursor(cols);
            MatrixCursor.RowBuilder row=c.newRow();
            for(String col:cols){
                if(OpenableColumns.DISPLAY_NAME.equals(col)) row.add(f.getName());
                else if(OpenableColumns.SIZE.equals(col)) row.add(f.length());
                else row.add(null);
            }
            return c;
        }
        @Override public Uri insert(Uri u,ContentValues v){throw new UnsupportedOperationException();}
        @Override public int delete(Uri u,String s,String[] args){throw new UnsupportedOperationException();}
        @Override public int update(Uri u,ContentValues v,String s,String[] args){throw new UnsupportedOperationException();}
    }
    private void installUpdate(boolean ask) {
        try {
            PackageManager pm=getPackageManager();
            if(!pm.canRequestPackageInstalls()){
                if(ask) startActivityForResult(new Intent(Settings.ACTION_MANAGE_UNKNOWN_APP_SOURCES,
                        Uri.parse("package:"+getPackageName())),43);
                else Toast.makeText(this,"Instalação não autorizada.",Toast.LENGTH_LONG).show();
                return;
            }
            PackageInfo current=pm.getPackageInfo(getPackageName(),PackageManager.GET_SIGNATURES);
            PackageInfo next=pm.getPackageArchiveInfo(apk(this).getPath(),PackageManager.GET_SIGNATURES);
            if(next==null || !getPackageName().equals(next.packageName) || next.versionCode<=current.versionCode ||
                current.signatures==null || !Arrays.equals(current.signatures,next.signatures)) {
                throw new SecurityException();
            }
            Intent install=new Intent(Intent.ACTION_VIEW).setDataAndType(UPDATE,MIME)
                .addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION);
            startActivity(install);
        } catch(Exception failed) {
            Toast.makeText(this,"Não foi possível instalar a atualização.",Toast.LENGTH_LONG).show();
        }
    }
    @Override protected void onActivityResult(int request,int result,Intent data){
        super.onActivityResult(request,result,data);
        if(request==43) installUpdate(false);
    }

    // Called by the Rust game thread. Respect the user's system haptics setting.
    public void action(int id) {
        runOnUiThread(() -> {
            if (isFinishing() || isDestroyed()) return;
            if (id >= 10 && id <= 12) { quality = id - 10; applyRefresh(); return; }
            if (id == 6) { installUpdate(true); return; }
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
