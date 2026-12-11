#include <jni.h>
#include <string>
#include <vector>
#include <android/log.h>
#include "whisper.h"

#define TAG "ttwhisper"

struct Cb { JNIEnv *env; jobject obj; jmethodID mid; };

static void on_progress(struct whisper_context *, struct whisper_state *, int p, void *ud) {
    Cb *cb = (Cb *) ud;
    if (cb && cb->obj) cb->env->CallVoidMethod(cb->obj, cb->mid, (jint) p);
}

static void json_esc(std::string &o, const char *s) {
    for (const unsigned char *p = (const unsigned char *) s; *p; p++) {
        unsigned char c = *p;
        if (c == '"' || c == '\\') { o += '\\'; o += (char) c; }
        else if (c < 0x20) { char b[8]; snprintf(b, sizeof b, "\\u%04x", c); o += b; }
        else o += (char) c;
    }
}

extern "C" JNIEXPORT jlong JNICALL
Java_com_ahmad_ttcaptions_Whisper_nInit(JNIEnv *env, jclass, jstring path) {
    const char *p = env->GetStringUTFChars(path, nullptr);
    whisper_context_params cp = whisper_context_default_params();
    cp.use_gpu = false;
    whisper_context *ctx = whisper_init_from_file_with_params(p, cp);
    env->ReleaseStringUTFChars(path, p);
    return (jlong) ctx;
}

extern "C" JNIEXPORT void JNICALL
Java_com_ahmad_ttcaptions_Whisper_nFree(JNIEnv *, jclass, jlong h) {
    if (h) whisper_free((whisper_context *) h);
}

/** returns JSON {"language":"xx","words":[{"w":..,"start":s,"end":s},...]} or null on failure */
extern "C" JNIEXPORT jbyteArray JNICALL
Java_com_ahmad_ttcaptions_Whisper_nRun(JNIEnv *env, jclass, jlong h, jfloatArray pcm, jstring lang, jint threads, jobject progress) {
    whisper_context *ctx = (whisper_context *) h;
    if (!ctx) return nullptr;
    jsize n = env->GetArrayLength(pcm);
    std::vector<float> buf(n);
    env->GetFloatArrayRegion(pcm, 0, n, buf.data());
    const char *lc = env->GetStringUTFChars(lang, nullptr);
    std::string language = lc && *lc ? lc : "auto";
    env->ReleaseStringUTFChars(lang, lc);

    whisper_full_params wp = whisper_full_default_params(WHISPER_SAMPLING_GREEDY);
    wp.n_threads = threads;
    wp.translate = false;
    wp.language = language.c_str();
    wp.detect_language = false;
    wp.print_progress = false; wp.print_realtime = false; wp.print_special = false; wp.print_timestamps = false;
    wp.token_timestamps = true;
    wp.max_len = 1;
    wp.split_on_word = true;
    wp.suppress_blank = true;
    wp.no_context = true;
    Cb cb{env, progress, nullptr};
    if (progress) {
        jclass c = env->GetObjectClass(progress);
        cb.mid = env->GetMethodID(c, "onProgress", "(I)V");
        wp.progress_callback = on_progress;
        wp.progress_callback_user_data = &cb;
    }
    if (whisper_full(ctx, wp, buf.data(), n) != 0) return nullptr;

    std::string out = "{\"language\":\"";
    int lid = whisper_full_lang_id(ctx);
    out += lid >= 0 ? whisper_lang_str(lid) : "";
    out += "\",\"words\":[";
    int ns = whisper_full_n_segments(ctx);
    bool first = true;
    for (int i = 0; i < ns; i++) {
        const char *t = whisper_full_get_segment_text(ctx, i);
        if (!t) continue;
        std::string s(t);
        size_t a = s.find_first_not_of(" \t\n"), b = s.find_last_not_of(" \t\n");
        if (a == std::string::npos) continue;
        s = s.substr(a, b - a + 1);
        if (s.empty() || s[0] == '[' || s[0] == '(') continue;
        double t0 = whisper_full_get_segment_t0(ctx, i) / 100.0, t1 = whisper_full_get_segment_t1(ctx, i) / 100.0;
        if (!first) out += ",";
        first = false;
        out += "{\"w\":\""; json_esc(out, s.c_str());
        char tb[64]; snprintf(tb, sizeof tb, "\",\"start\":%.2f,\"end\":%.2f}", t0, t1 > t0 ? t1 : t0 + 0.2);
        out += tb;
    }
    out += "]}";
    jbyteArray r = env->NewByteArray((jsize) out.size());
    env->SetByteArrayRegion(r, 0, (jsize) out.size(), (const jbyte *) out.data());
    return r;
}
