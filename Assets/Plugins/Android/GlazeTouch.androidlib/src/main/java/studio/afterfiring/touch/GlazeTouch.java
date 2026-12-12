package studio.afterfiring.touch;

import android.app.Activity;
import android.content.Context;
import android.media.AudioAttributes;
import android.os.Build;
import android.os.VibrationAttributes;
import android.os.VibrationEffect;
import android.os.Vibrator;
import android.os.VibratorManager;
import android.provider.Settings;
import android.view.HapticFeedbackConstants;
import android.view.View;

public final class GlazeTouch {
    private static final int PICK = 1;
    private static final int CLICK = 2;
    private static final int GLAZE = 3;
    private static final int LIFT = 4;
    private static final int JOIN = 5;
    private static final int FIRED = 6;
    private static final int PREVIEW = 7;

    private GlazeTouch() {}

    public static void play(Activity activity, int cue) {
        if (activity == null) return;
        activity.runOnUiThread(() -> {
            try {
                Vibrator motor = getMotor(activity);
                if (motor == null || !motor.hasVibrator()) return;
                if (cue == 0) {
                    motor.cancel();
                    return;
                }
                if (activity.isFinishing() || activity.isDestroyed() || !activity.hasWindowFocus()) return;
                View view = activity.getWindow().getDecorView();
                if (!view.isHapticFeedbackEnabled() || !allowsFeedback(activity)) return;
                if (!motor.hasAmplitudeControl()) {
                    view.performHapticFeedback(getSystemEffect(cue));
                    return;
                }
                VibrationEffect effect = makeEffect(cue);
                if (effect == null) return;
                if (Build.VERSION.SDK_INT >= 33) {
                    motor.vibrate(effect, VibrationAttributes.createForUsage(VibrationAttributes.USAGE_TOUCH));
                } else {
                    vibrateAsTouch(motor, effect);
                }
            } catch (RuntimeException ignored) {
            }
        });
    }

    @SuppressWarnings("deprecation")
    private static Vibrator getMotor(Context context) {
        if (Build.VERSION.SDK_INT >= 31) {
            VibratorManager manager = context.getSystemService(VibratorManager.class);
            return manager == null ? null : manager.getDefaultVibrator();
        }
        return context.getSystemService(Vibrator.class);
    }

    @SuppressWarnings("deprecation")
    private static boolean allowsFeedback(Context context) {
        if (Build.VERSION.SDK_INT >= 33) return true;
        return Settings.System.getInt(context.getContentResolver(), Settings.System.HAPTIC_FEEDBACK_ENABLED, 1) != 0;
    }

    @SuppressWarnings("deprecation")
    private static void vibrateAsTouch(Vibrator motor, VibrationEffect effect) {
        AudioAttributes attributes = new AudioAttributes.Builder()
                .setContentType(AudioAttributes.CONTENT_TYPE_SONIFICATION)
                .setUsage(AudioAttributes.USAGE_ASSISTANCE_SONIFICATION)
                .build();
        motor.vibrate(effect, attributes);
    }

    private static int getSystemEffect(int cue) {
        if (cue == FIRED && Build.VERSION.SDK_INT >= 30) return HapticFeedbackConstants.CONFIRM;
        if (cue == CLICK || cue == PICK) return HapticFeedbackConstants.CLOCK_TICK;
        return HapticFeedbackConstants.KEYBOARD_TAP;
    }

    private static VibrationEffect makeEffect(int cue) {
        switch (cue) {
            case PICK: return VibrationEffect.createOneShot(9, 58);
            case CLICK: return VibrationEffect.createOneShot(7, 74);
            case GLAZE: return VibrationEffect.createOneShot(14, 86);
            case LIFT: return VibrationEffect.createWaveform(
                    new long[] {10, 27, 12}, new int[] {48, 0, 84}, -1);
            case JOIN: return VibrationEffect.createOneShot(17, 114);
            case FIRED: return VibrationEffect.createWaveform(
                    new long[] {14, 58, 21}, new int[] {74, 0, 130}, -1);
            case PREVIEW: return VibrationEffect.createOneShot(12, 86);
            default: return null;
        }
    }
}
