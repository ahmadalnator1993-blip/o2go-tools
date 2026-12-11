"""TrustTalk Captions — transcription proxy.

The app uploads the audio track of a video here; this server forwards it to an OpenAI-compatible
Whisper endpoint and returns word-level timestamps. API keys live only on the server.

Run:
    pip install fastapi uvicorn httpx python-multipart
    API_BASE=https://api.openai.com/v1 API_KEY=... MODEL=whisper-1 uvicorn transcribe_proxy:app --host 0.0.0.0 --port 8080

Env:
    API_BASE   OpenAI-compatible base URL (e.g. https://api.openai.com/v1 or https://api.groq.com/openai/v1)
    API_KEY    secret key for that provider
    MODEL      whisper-1 / whisper-large-v3 (default whisper-1)
    APP_TOKEN  optional shared token the app sends in the X-App-Token header
    MAX_MB     max upload size in MB (default 25)

Response: {"language": "ar", "duration": 12.3, "words": [{"w": "...", "start": 0.12, "end": 0.48}, ...]}
"""
import os

import httpx
from fastapi import FastAPI, File, Form, Header, HTTPException, UploadFile

API_BASE = os.environ.get("API_BASE", "https://api.openai.com/v1").rstrip("/")
API_KEY = os.environ.get("API_KEY", "")
MODEL = os.environ.get("MODEL", "whisper-1")
APP_TOKEN = os.environ.get("APP_TOKEN", "")
MAX_MB = float(os.environ.get("MAX_MB", "25"))

app = FastAPI(title="TrustTalk Captions proxy")


@app.get("/health")
def health():
    return {"ok": True, "model": MODEL}


@app.post("/transcribe")
async def transcribe(
    file: UploadFile = File(...),
    language: str = Form(""),
    x_app_token: str = Header(default=""),
):
    if APP_TOKEN and x_app_token != APP_TOKEN:
        raise HTTPException(401, "bad token")
    if not API_KEY:
        raise HTTPException(500, "server not configured")
    data = await file.read()
    if len(data) > MAX_MB * 1024 * 1024:
        raise HTTPException(413, "file too large")

    form = {
        "model": MODEL,
        "response_format": "verbose_json",
        "timestamp_granularities[]": "word",
    }
    if language:
        form["language"] = language
    files = {"file": (file.filename or "audio.m4a", data, file.content_type or "audio/mp4")}
    async with httpx.AsyncClient(timeout=300) as cli:
        r = await cli.post(
            f"{API_BASE}/audio/transcriptions",
            headers={"Authorization": f"Bearer {API_KEY}"},
            data=form,
            files=files,
        )
    if r.status_code != 200:
        raise HTTPException(502, f"upstream {r.status_code}: {r.text[:300]}")
    j = r.json()

    words = []
    for w in j.get("words") or []:
        t = (w.get("word") or "").strip()
        if t:
            words.append({"w": t, "start": round(float(w["start"]), 3), "end": round(float(w["end"]), 3)})
    # fallback: some providers only return segments — spread each segment's words evenly
    if not words:
        for seg in j.get("segments") or []:
            toks = (seg.get("text") or "").split()
            if not toks:
                continue
            s, e = float(seg["start"]), float(seg["end"])
            step = (e - s) / len(toks)
            for i, t in enumerate(toks):
                words.append({"w": t, "start": round(s + i * step, 3), "end": round(s + (i + 1) * step, 3)})

    return {"language": j.get("language", language), "duration": j.get("duration"), "words": words}
