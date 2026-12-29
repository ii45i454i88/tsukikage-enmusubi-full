package com.tsukikage.enmusubi;

import android.app.Activity;
import android.content.Intent;
import android.graphics.Bitmap;
import android.graphics.BitmapFactory;
import android.net.Uri;
import android.os.Bundle;
import android.util.Log;

import com.unity3d.player.UnityPlayer;
import com.unity3d.player.UnityPlayerActivity;

import java.io.File;
import java.io.FileOutputStream;
import java.io.InputStream;
import java.nio.ByteBuffer;
import java.nio.ByteOrder;

/**
 * 自定义立绘选择器：继承 UnityPlayerActivity，接收 ACTION_GET_CONTENT 的结果并回调 C#。
 * 结果通过 UnitySendMessage 发给 GameApp.OnAndroidPortraitPicked。
 */
public class CustomPickerActivity extends UnityPlayerActivity
{
    private static final String TAG = "TsukikagePicker";
    private static final int PICK_REQUEST = 41731;
    private static final int MODEL_REQUEST = 41732;
    private static final int MAX_SIDE = 1600;

    private String pendingWho = "";
    private int pendingMood = 0;
    private String pendingModelWho = "";

    @Override
    protected void onCreate(Bundle savedInstanceState)
    {
        super.onCreate(savedInstanceState);
    }

    public void pickPortrait(String who, int mood)
    {
        pendingWho = who == null ? "" : who;
        pendingMood = mood;
        try
        {
            Intent intent = new Intent(Intent.ACTION_GET_CONTENT);
            intent.setType("image/*");
            intent.addCategory(Intent.CATEGORY_OPENABLE);
            startActivityForResult(Intent.createChooser(intent, "选择自定义立绘"), PICK_REQUEST);
        }
        catch (Exception e)
        {
            Log.e(TAG, "open picker failed", e);
            UnityPlayer.UnitySendMessage("GameApp", "OnAndroidPortraitPicked",
                    "ERROR|" + pendingWho + "|" + pendingMood + "|" + e.getMessage());
        }
    }

    public void pickModel(String who)
    {
        pendingModelWho = who == null ? "" : who;
        try
        {
            Intent intent = new Intent(Intent.ACTION_GET_CONTENT);
            intent.setType("*/*");
            intent.addCategory(Intent.CATEGORY_OPENABLE);
            startActivityForResult(Intent.createChooser(intent, "选择 3D 模型 / ZIP"), MODEL_REQUEST);
        }
        catch (Exception e)
        {
            Log.e(TAG, "open model picker failed", e);
            UnityPlayer.UnitySendMessage("GameApp", "OnAndroidModelPicked",
                    "ERROR|" + pendingModelWho + "|" + e.getMessage());
        }
    }

    @Override
    protected void onActivityResult(int requestCode, int resultCode, Intent data)
    {
        super.onActivityResult(requestCode, resultCode, data);

        if (requestCode == MODEL_REQUEST)
        {
            String result = "CANCEL|" + pendingModelWho;
            if (resultCode == Activity.RESULT_OK && data != null && data.getData() != null)
            {
                try
                {
                    Uri uri = data.getData();
                    File file = copyPickedFile(uri);
                    result = "OK|" + pendingModelWho + "|" + file.getAbsolutePath();
                }
                catch (Exception e)
                {
                    Log.e(TAG, "copy picked model failed", e);
                    result = "ERROR|" + pendingModelWho + "|" + e.getMessage();
                }
            }
            UnityPlayer.UnitySendMessage("GameApp", "OnAndroidModelPicked", result);
            return;
        }

        if (requestCode != PICK_REQUEST) return;

        String result = "CANCEL|" + pendingWho + "|" + pendingMood;
        if (resultCode == Activity.RESULT_OK && data != null && data.getData() != null)
        {
            try
            {
                Uri uri = data.getData();
                File file = savePickedPortrait(uri);
                result = "OK|" + pendingWho + "|" + pendingMood + "|" + file.getAbsolutePath();
            }
            catch (OutOfMemoryError e)
            {
                Log.e(TAG, "decode picked image out of memory", e);
                result = "ERROR|" + pendingWho + "|" + pendingMood + "|图片过大，请换一张较小的图";
            }
            catch (Exception e)
            {
                Log.e(TAG, "decode picked image failed", e);
                result = "ERROR|" + pendingWho + "|" + pendingMood + "|" + e.getMessage();
            }
        }

        UnityPlayer.UnitySendMessage("GameApp", "OnAndroidPortraitPicked", result);
    }

    /** 原样复制任意模型/压缩包，不做图片解码，避免大文件 OOM。 */
    private File copyPickedFile(Uri uri) throws Exception
    {
        String name = "model_" + System.currentTimeMillis();
        try
        {
            android.database.Cursor cursor = getContentResolver().query(uri, null, null, null, null);
            if (cursor != null)
            {
                try
                {
                    if (cursor.moveToFirst())
                    {
                        int idx = cursor.getColumnIndex(android.provider.OpenableColumns.DISPLAY_NAME);
                        if (idx >= 0)
                        {
                            String display = cursor.getString(idx);
                            if (display != null && display.length() > 0)
                            {
                                int dot = display.lastIndexOf('.');
                                String ext = dot >= 0 ? display.substring(dot).toLowerCase() : "";
                                if (ext.length() > 8) ext = "";
                                name = "model_" + System.currentTimeMillis() + ext;
                            }
                        }
                    }
                }
                finally { cursor.close(); }
            }
        }
        catch (Exception ignored) { }

        File base = getExternalFilesDir(null);
        if (base == null) base = getFilesDir();
        File dir = new File(base, "CustomModels");
        if (!dir.exists()) dir.mkdirs();
        File file = new File(dir, name);
        InputStream input = getContentResolver().openInputStream(uri);
        if (input == null) throw new Exception("无法读取模型文件");
        FileOutputStream output = new FileOutputStream(file);
        try
        {
            byte[] buffer = new byte[8192];
            int n;
            while ((n = input.read(buffer)) > 0) output.write(buffer, 0, n);
            output.flush();
        }
        finally
        {
            try { input.close(); } catch (Exception ignored) {}
            try { output.close(); } catch (Exception ignored) {}
        }
        return file;
    }

    /**
     * 把系统选择器返回的图片解码成 Unity 可直接上传的 RGBA 原始数据。
     * Android 上 Texture2D.LoadImage 依赖 libtuanjie 的 PNG 解码，在部分 x86 转译设备会触发 SIGILL，
     * 因此原生层先做尺寸校验、缩放和像素转换，游戏端只调用 LoadRawTextureData。
     * 文件格式：小端 int width、int height，随后是自下而上的 RGBA8888 像素。
     */
    private File savePickedPortrait(Uri uri) throws Exception
    {
        BitmapFactory.Options bounds = new BitmapFactory.Options();
        bounds.inJustDecodeBounds = true;
        InputStream probe = getContentResolver().openInputStream(uri);
        if (probe == null) throw new Exception("无法读取图片");
        try { BitmapFactory.decodeStream(probe, null, bounds); }
        finally { try { probe.close(); } catch (Exception ignored) {} }

        int srcW = bounds.outWidth;
        int srcH = bounds.outHeight;
        if (srcW <= 0 || srcH <= 0) throw new Exception("无法识别图片格式，请使用 PNG / JPG / WEBP");
        if (srcW < 64 || srcH < 64) throw new Exception("图片尺寸太小，至少需要 64×64");

        int sample = 1;
        while (Math.max(srcW, srcH) / sample > MAX_SIDE * 2) sample *= 2;

        BitmapFactory.Options opts = new BitmapFactory.Options();
        opts.inSampleSize = sample;
        opts.inPreferredConfig = Bitmap.Config.ARGB_8888;
        InputStream input = getContentResolver().openInputStream(uri);
        if (input == null) throw new Exception("无法读取图片");
        Bitmap bitmap = null;
        try
        {
            bitmap = BitmapFactory.decodeStream(input, null, opts);
        }
        finally { try { input.close(); } catch (Exception ignored) {} }
        if (bitmap == null) throw new Exception("无法识别图片格式，请使用 PNG / JPG / WEBP");

        try
        {
            int w = bitmap.getWidth();
            int h = bitmap.getHeight();
            int longest = Math.max(w, h);
            if (longest > MAX_SIDE)
            {
                float scale = MAX_SIDE / (float) longest;
                int nw = Math.max(1, Math.round(w * scale));
                int nh = Math.max(1, Math.round(h * scale));
                Bitmap scaled = Bitmap.createScaledBitmap(bitmap, nw, nh, true);
                if (scaled != bitmap)
                {
                    bitmap.recycle();
                    bitmap = scaled;
                    w = nw;
                    h = nh;
                }
            }

            int[] argb = new int[w * h];
            bitmap.getPixels(argb, 0, w, 0, 0, w, h);

            ByteBuffer buffer = ByteBuffer.allocate(8 + w * h * 4).order(ByteOrder.LITTLE_ENDIAN);
            buffer.putInt(w);
            buffer.putInt(h);
            // Unity 纹理原始数据从底部开始，这里同步翻转，避免导入后上下颠倒。
            for (int y = h - 1; y >= 0; y--)
            {
                int row = y * w;
                for (int x = 0; x < w; x++)
                {
                    int c = argb[row + x];
                    buffer.put((byte) ((c >> 16) & 0xff));
                    buffer.put((byte) ((c >> 8) & 0xff));
                    buffer.put((byte) (c & 0xff));
                    buffer.put((byte) ((c >>> 24) & 0xff));
                }
            }

            File base = getExternalFilesDir(null);
            if (base == null) base = getFilesDir();
            File dir = new File(base, "CustomPortraits");
            if (!dir.exists()) dir.mkdirs();
            File file = new File(dir, "android_" + System.currentTimeMillis() + ".raw");
            FileOutputStream output = new FileOutputStream(file);
            try { output.write(buffer.array()); output.flush(); }
            finally { try { output.close(); } catch (Exception ignored) {} }
            return file;
        }
        finally
        {
            if (bitmap != null && !bitmap.isRecycled()) bitmap.recycle();
        }
    }
}
