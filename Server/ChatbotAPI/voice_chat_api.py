from fastapi import FastAPI, File, UploadFile
from fastapi.responses import JSONResponse
import uvicorn
import json
import base64
import tempfile
from io import BytesIO
import vosk
from openai import OpenAI

# 🔑 OpenAI client
client = OpenAI(api_key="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")  # kendi API key’in

# 🎙️ Vosk model
samplerate = 16000
vosk_model_path = "/Users/pelinkonak/UnityChatBot/Server/ChatbotAPI/vosk-model-small-tr-0.3"
model = vosk.Model(vosk_model_path)

app = FastAPI()


def transcribe_audio(audio_bytes: bytes) -> str:
    """Vosk ile sesi yazıya döker"""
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


def get_ai_response(prompt: str) -> str:
    """GPT-4o ile metin yanıtı al"""
    response = client.chat.completions.create(
        model="gpt-4o",
        messages=[{"role": "user", "content": prompt}]
    )
    return response.choices[0].message.content


from pydub import AudioSegment



def synthesize_speech(text: str) -> str:
    """GPT yanıtını sese çevir, ffmpeg ile 16-bit mono wav yap, base64 döndür"""
    with client.audio.speech.with_streaming_response.create(
        model="gpt-4o-mini-tts",
        voice="nova",
        input=text
    ) as response:
        with tempfile.NamedTemporaryFile(delete=False, suffix=".mp3") as f:
            temp_mp3_path = f.name
            response.stream_to_file(temp_mp3_path)

    # 🎯 MP3 → WAV dönüşüm (pydub + ffmpeg)
    sound = AudioSegment.from_file(temp_mp3_path, format="mp3")
    fixed = sound.set_frame_rate(16000).set_channels(1).set_sample_width(2)

    # debug için isteğe bağlı kaydet
    fixed.export("debug_fixed.wav", format="wav")

    buf = BytesIO()
    fixed.export(buf, format="wav")
    audio_bytes = buf.getvalue()

    return base64.b64encode(audio_bytes).decode("utf-8")





@app.post("/chat")
async def chat(file: UploadFile = File(...)):
    audio_bytes = await file.read()
    user_text = transcribe_audio(audio_bytes)

    if not user_text:
        return JSONResponse(content={"error": "Sesi anlayamadım."}, status_code=400)

    ai_response = get_ai_response(user_text)
    audio_base64 = synthesize_speech(ai_response)

    return {
        "input_text": user_text,
        "response_text": ai_response,
        "response_audio_base64": audio_base64
    }

    

if __name__ == "__main__":
    uvicorn.run(app, host="127.0.0.1", port=8000)
