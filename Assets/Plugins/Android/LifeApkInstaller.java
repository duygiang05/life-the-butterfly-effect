package com.lifestudio.updater;

import android.app.Activity;
import android.app.PendingIntent;
import android.content.Context;
import android.content.Intent;
import android.content.pm.PackageInstaller;
import android.net.Uri;
import android.os.Build;
import android.provider.Settings;
import android.util.Log;

import java.io.File;
import java.io.FileInputStream;
import java.io.InputStream;
import java.io.OutputStream;

/**
 * Native Android PackageInstaller bridge for seamless in-app APK updates (API 26+).
 * Uses Android's built-in PackageInstaller.Session API (no external storage permissions or FileProvider required).
 */
public final class LifeApkInstaller {
    private static final String TAG = "LifeApkInstaller";
    public static final String ACTION_INSTALL_RESULT = "com.lifestudio.butterflyeffect.INSTALL_UPDATE_RESULT";

    public static boolean canInstallPackages(Activity activity) {
        if (activity == null) return false;
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.O) {
            return activity.getPackageManager().canRequestPackageInstalls();
        }
        return true;
    }

    public static void openUnknownSourcesSettings(Activity activity) {
        if (activity == null) return;
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.O) {
            Intent intent = new Intent(Settings.ACTION_MANAGE_UNKNOWN_APP_SOURCES);
            intent.setData(Uri.parse("package:" + activity.getPackageName()));
            intent.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK);
            activity.startActivity(intent);
        }
    }

    /**
     * Streams the verified APK file into Android PackageInstaller and prompts the native system update dialog.
     * Returns "OK", "PERMISSION_REQUIRED", or "ERROR:<reason>".
     */
    public static String installApk(Activity activity, String apkPath) {
        if (activity == null) return "ERROR:Activity is null";
        if (apkPath == null || apkPath.isEmpty()) return "ERROR:Empty apkPath";

        File apkFile = new File(apkPath);
        if (!apkFile.exists() || apkFile.length() <= 0) {
            return "ERROR:APK file not found";
        }

        if (!canInstallPackages(activity)) {
            openUnknownSourcesSettings(activity);
            return "PERMISSION_REQUIRED";
        }

        PackageInstaller.Session session = null;
        try {
            Context appCtx = activity.getApplicationContext();
            PackageInstaller installer = appCtx.getPackageManager().getPackageInstaller();
            PackageInstaller.SessionParams params =
                    new PackageInstaller.SessionParams(PackageInstaller.SessionParams.MODE_FULL_INSTALL);
            params.setSize(apkFile.length());
            params.setAppPackageName(appCtx.getPackageName());

            int sessionId = installer.createSession(params);
            session = installer.openSession(sessionId);

            try (InputStream in = new FileInputStream(apkFile);
                 OutputStream out = session.openWrite("life_update.apk", 0, apkFile.length())) {
                byte[] buffer = new byte[65536];
                int read;
                while ((read = in.read(buffer)) != -1) {
                    out.write(buffer, 0, read);
                }
                session.fsync(out);
            }

            Intent callbackIntent = new Intent(appCtx, LifeInstallReceiver.class);
            callbackIntent.setAction(ACTION_INSTALL_RESULT);

            int flags = PendingIntent.FLAG_UPDATE_CURRENT;
            if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.S) {
                flags |= PendingIntent.FLAG_MUTABLE;
            }
            PendingIntent pendingIntent = PendingIntent.getBroadcast(appCtx, sessionId, callbackIntent, flags);
            session.commit(pendingIntent.getIntentSender());
            session.close();
            session = null;

            Log.i(TAG, "Committed PackageInstaller session " + sessionId + " for " + apkPath);
            return "OK";
        } catch (Exception ex) {
            Log.e(TAG, "Failed to install APK: " + ex.getMessage(), ex);
            if (session != null) {
                try { session.abandon(); } catch (Exception ignored) { }
            }
            return "ERROR:" + ex.getMessage();
        }
    }
}
