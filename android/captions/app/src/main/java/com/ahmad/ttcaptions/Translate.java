package com.ahmad.ttcaptions;

import com.google.mlkit.common.model.DownloadConditions;
import com.google.mlkit.nl.translate.TranslateLanguage;
import com.google.mlkit.nl.translate.Translation;
import com.google.mlkit.nl.translate.Translator;
import com.google.mlkit.nl.translate.TranslatorOptions;

/** On-device translation (Google ML Kit). Models (~30 MB per language) download once on first use. */
final class Translate {
    interface Done { void ok(String[] out); void fail(String err); void progress(String what); }

    private Translate() { }

    static void run(String from, String to, String[] texts, Done done) {
        String src = TranslateLanguage.fromLanguageTag(from), dst = TranslateLanguage.fromLanguageTag(to);
        if (src == null) { done.fail("unsupported source language: " + from); return; }
        if (dst == null) { done.fail("unsupported target language: " + to); return; }
        if (src.equals(dst)) { done.ok(texts); return; }
        final Translator tr = Translation.getClient(new TranslatorOptions.Builder().setSourceLanguage(src).setTargetLanguage(dst).build());
        done.progress("model");
        tr.downloadModelIfNeeded(new DownloadConditions.Builder().build())
            .addOnSuccessListener(v -> next(tr, texts, new String[texts.length], 0, done))
            .addOnFailureListener(e -> { tr.close(); done.fail(String.valueOf(e.getMessage())); });
    }

    private static void next(Translator tr, String[] in, String[] out, int i, Done done) {
        if (i >= in.length) { tr.close(); done.ok(out); return; }
        if (in[i] == null || in[i].trim().isEmpty()) { out[i] = ""; next(tr, in, out, i + 1, done); return; }
        tr.translate(in[i])
            .addOnSuccessListener(s -> { out[i] = s; if (i % 3 == 0) done.progress((i + 1) + "/" + in.length); next(tr, in, out, i + 1, done); })
            .addOnFailureListener(e -> { tr.close(); done.fail(String.valueOf(e.getMessage())); });
    }
}
