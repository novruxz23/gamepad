package com.pad;

import android.app.*;
import android.os.*;
import android.view.*;
import android.webkit.*;
import android.widget.EditText;

public class MainActivity extends Activity {
    private WebView web;

    @Override protected void onCreate(Bundle b) {
        super.onCreate(b);
        getWindow().addFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON);
        if (Build.VERSION.SDK_INT >= 28) { // centik tarafinda siyah serit kalmasin
            WindowManager.LayoutParams p = getWindow().getAttributes();
            p.layoutInDisplayCutoutMode = WindowManager.LayoutParams.LAYOUT_IN_DISPLAY_CUTOUT_MODE_SHORT_EDGES;
            getWindow().setAttributes(p);
        }
        web = new WebView(this);
        web.setBackgroundColor(0xff110e1e);
        web.getSettings().setJavaScriptEnabled(true);
        web.getSettings().setDomStorageEnabled(true);
        web.setWebViewClient(new WebViewClient());
        web.addJavascriptInterface(this, "Native");
        setContentView(web);
        String url = getPreferences(0).getString("url", "");
        if (url.isEmpty()) ask(); else web.loadUrl(url);
    }

    @JavascriptInterface public void vibrate(int ms) {
        Vibrator v = (Vibrator) getSystemService(VIBRATOR_SERVICE);
        if (ms <= 0) v.cancel();
        else v.vibrate(VibrationEffect.createOneShot(ms, 255), // 255 = en yuksek guc
            new android.media.AudioAttributes.Builder().setUsage(android.media.AudioAttributes.USAGE_GAME).build());
    }

    private void ask() {
        EditText in = new EditText(this);
        in.setSingleLine();
        in.setHint("http://192.168.1.5:8000/?k=ANAHTAR");
        in.setText(getPreferences(0).getString("url", ""));
        new AlertDialog.Builder(this).setTitle("PC adresi").setView(in)
            .setPositiveButton("Bağlan", (d, w) -> {
                String url = in.getText().toString().trim();
                getPreferences(0).edit().putString("url", url).apply();
                web.loadUrl(url);
            }).show();
    }

    @Override public void onBackPressed() { ask(); }

    @Override public void onWindowFocusChanged(boolean focus) {
        super.onWindowFocusChanged(focus);
        if (focus) getWindow().getDecorView().setSystemUiVisibility(View.SYSTEM_UI_FLAG_IMMERSIVE_STICKY
            | View.SYSTEM_UI_FLAG_FULLSCREEN | View.SYSTEM_UI_FLAG_HIDE_NAVIGATION);
    }
}
