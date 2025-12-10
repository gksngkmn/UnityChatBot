from fastapi import FastAPI, File, UploadFile, Form
from fastapi.responses import JSONResponse
import uvicorn
import json
import base64
import tempfile
from io import BytesIO
import vosk
from openai import OpenAI

# 🔑 OpenAI client
client = OpenAI(
    api_key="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"
)

# 🎙️ Vosk model
samplerate = 16000
vosk_model_path = "/Users/cengizhankaraman/Desktop/UnityChatBotMain/UnityChatBot/Server/ChatbotAPI/vosk-model-small-tr-0.3"
model = vosk.Model(vosk_model_path)

app = FastAPI()

# -----------------------------------------------------------
# 🎯 KATEGORİ → MODEL EŞLEŞTİRME
# -----------------------------------------------------------
MODEL_MAP = {
    "engineering": "gpt-4o",          # mühendislik için en güçlü model
    "social": "gpt-4o-mini",          # sosyal bilimler için daha hızlı
    "health": "gpt-4o",               # tıbbi sorular için güçlü model
    "general": "gpt-4o-mini",         # genel kullanım
}

DEFAULT_MODEL = "gpt-4o"             # Hiç seçim yoksa
# -----------------------------------------------------------


def transcribe_audio(audio_bytes: bytes) -> str:
    from io import BytesIO
    rec = vosk.KaldiRecognizer(model, samplerate)
    rec.SetWords(True)
    wf = BytesIO(audio_bytes)

    while True:
        data = wf.read(4000)
        if len(data) == 0:
            break
        rec.AcceptWaveform(data)

    result = json.loads(rec.FinalResult())
    return result.get("text", "")


# -----------------------------------------------------------
# 🔥 GPT MODEL SEÇİMİ ENJEKTE EDİLDİ
# -----------------------------------------------------------
def get_ai_response(prompt: str, model_name: str) -> str:
    """Kategoriye göre seçilen GPT modeli ile yanıt üret"""

    response = client.chat.completions.create(
        model=model_name,
        messages=[{"role": "user", "content": prompt}]
    )
    return response.choices[0].message.content


from pydub import AudioSegment


def synthesize_speech(text: str) -> str:
    """GPT yanıtını sese çevirip base64 döndür"""
    with client.audio.speech.with_streaming_response.create(
        model="gpt-4o-mini-tts",
        voice="nova",
        input=text
    ) as response:
        with tempfile.NamedTemporaryFile(delete=False, suffix=".mp3") as f:
            temp_mp3_path = f.name
            response.stream_to_file(temp_mp3_path)

    sound = AudioSegment.from_file(temp_mp3_path, format="mp3")
    fixed = sound.set_frame_rate(16000).set_channels(1).set_sample_width(2)

    fixed.export("debug_fixed.wav", format="wav")

    buf = BytesIO()
    fixed.export(buf, format="wav")
    audio_bytes = buf.getvalue()

    return base64.b64encode(audio_bytes).decode("utf-8")



# -----------------------------------------------------------
# 🎤 CHAT ENDPOINT — KATEGORİ EKLENDİ
# -----------------------------------------------------------
@app.post("/chat")
async def chat(
    file: UploadFile = File(...),
    discipline: str = Form(default="general")   # Unity'den gelecek kategori
):
    audio_bytes = await file.read()
    user_text = transcribe_audio(audio_bytes)

    if not user_text:
        return JSONResponse(content={"error": "Sesi anlayamadım."}, status_code=400)

    # Kullanıcının seçtiği modele göre GPT seç
    model_name = MODEL_MAP.get(discipline.lower(), DEFAULT_MODEL)

    ai_response = get_ai_response(user_text, model_name)
    audio_base64 = synthesize_speech(ai_response)

    return {
        "discipline": discipline,
        "used_model": model_name,
        "input_text": user_text,
        "response_text": ai_response,
        "response_audio_base64": audio_base64
    }


if __name__ == "__main__":
    uvicorn.run(app, host="127.0.0.1", port=8000)
