package com.advaitagranthaah.reader.data

import android.app.ActivityManager
import android.app.ApplicationExitInfo
import android.content.Context
import android.os.Build
import java.io.File

/** Local, opt-in export for test builds. Never reads logcat or other apps' data. */
internal object CrashReport {
    private const val FILE_NAME = "last-app-crash.txt"
    private var installed = false

    fun isEnabled(context: Context): Boolean =
        context.packageName.endsWith(".beta") || context.packageName.endsWith(".alpha")

    @Synchronized
    fun install(context: Context) {
        if (!isEnabled(context) || installed) return
        val previous = Thread.getDefaultUncaughtExceptionHandler() ?: return
        val file = File(context.noBackupFilesDir, FILE_NAME)
        Thread.setDefaultUncaughtExceptionHandler { thread, error ->
            try {
                file.bufferedWriter().use { out ->
                    out.appendLine("Uncaught app exception (${System.currentTimeMillis()} ms since epoch)")
                    var cause: Throwable? = error
                    repeat(5) {
                        val current = cause ?: return@repeat
                        // Messages can contain user input; only keep exception types and frames.
                        out.appendLine(current.javaClass.name)
                        current.stackTrace.take(72).forEach { out.appendLine("  at $it") }
                        cause = current.cause
                    }
                }
            } catch (_: Throwable) {
                // The process may be out of memory. Preserve Android's normal crash handling.
            } finally {
                previous.uncaughtException(thread, error)
            }
        }
        installed = true
    }

    fun text(context: Context): String = buildString {
        @Suppress("DEPRECATION")
        val version = context.packageManager.getPackageInfo(context.packageName, 0).versionName
        appendLine("Advaita GranthaaH $version — app crash report")
        appendLine("Android API ${Build.VERSION.SDK_INT}")
        val file = File(context.noBackupFilesDir, FILE_NAME)
        if (file.isFile) {
            appendLine()
            appendLine(file.readText())
        } else {
            appendLine("No uncaught app exception recorded.")
        }
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.R) {
            appendLine()
            appendLine("Recent Android exit reasons for this app:")
            val exits = context.getSystemService(ActivityManager::class.java)
                ?.getHistoricalProcessExitReasons(context.packageName, 0, 5).orEmpty()
            if (exits.isEmpty()) appendLine("No exit records available.")
            for (exit in exits) {
                val label = when (exit.reason) {
                    ApplicationExitInfo.REASON_ANR -> "not responding (ANR)"
                    ApplicationExitInfo.REASON_CRASH -> "app exception"
                    ApplicationExitInfo.REASON_CRASH_NATIVE -> "native crash"
                    ApplicationExitInfo.REASON_LOW_MEMORY -> "low memory"
                    ApplicationExitInfo.REASON_SIGNALED -> "terminated by signal"
                    ApplicationExitInfo.REASON_EXIT_SELF -> "app exited"
                    ApplicationExitInfo.REASON_USER_REQUESTED -> "user or system requested stop"
                    else -> "other"
                }
                appendLine("${exit.timestamp} ms since epoch: $label (reason ${exit.reason}, status ${exit.status})")
            }
        }
    }
}
