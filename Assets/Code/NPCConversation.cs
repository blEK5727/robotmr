using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using System.Text;
using Newtonsoft.Json;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;
using TMPro;

public class NPCConversation : MonoBehaviour
{

    string apiKey = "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";
    AudioSource audioSource;
    AudioClip recording;
    bool isRecording = false;

    public TextMeshPro statusText; // drag a TextMeshPro object here in Inspector

    [System.Serializable] class WhisperResponse { public string text; }
    [System.Serializable] class ChatRequest { public string model; public ChatMessage[] messages; }
    [System.Serializable] class ChatMessage { public string role; public string content; }
    [System.Serializable] class ChatResponse { public ChatChoice[] choices; }
    [System.Serializable] class ChatChoice { public ChatMessage message; }
    [System.Serializable] class TTSRequest { public string model; public string voice; public string input; }

    void SetStatus(string msg)
    {
        Debug.Log(msg);
        if (statusText != null) statusText.text = msg;
    }

    void Start()
    {
        audioSource = GetComponent<AudioSource>();
        SetStatus("Hold SPACE to talk");
    }

    void Update()
    {
        UnityEngine.XR.InputDevice rightHand = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
        rightHand.TryGetFeatureValue(CommonUsages.primaryButton, out bool aButton);
        if (aButton && !isRecording) StartRecording();
        if (!aButton && isRecording) StopAndProcess();
    }

    void StartRecording()
    {
        isRecording = true;
        SetStatus("Listening...");
        recording = Microphone.Start(null, false, 10, 16000);
    }

    void StopAndProcess()
    {
        if (!isRecording) return;
        isRecording = false;
        Microphone.End(null);
        SetStatus("Thinking...");
        StartCoroutine(Pipeline());
    }

    IEnumerator Pipeline()
    {
        string userText = "";

        yield return StartCoroutine(Transcribe(recording, result =>
        {
            userText = result;
        }));

        SetStatus("You said: " + userText);
        yield return new WaitForSeconds(1f);

        string npcReply = "";
        yield return StartCoroutine(Chat(userText, result =>
        {
            npcReply = result;
        }));

        SetStatus("NPC: " + npcReply);
        yield return StartCoroutine(Speak(npcReply));
        SetStatus("Hold SPACE to talk");
    }

    IEnumerator Transcribe(AudioClip clip, System.Action<string> callback)
    {
        byte[] wav = WavUtility.FromAudioClip(clip);
        WWWForm form = new WWWForm();
        form.AddBinaryData("file", wav, "audio.wav", "audio/wav");
        form.AddField("model", "whisper-1");

        var req = UnityWebRequest.Post("https://api.openai.com/v1/audio/transcriptions", form);
        req.SetRequestHeader("Authorization", "Bearer " + apiKey);
        yield return req.SendWebRequest();

        if (req.result != UnityWebRequest.Result.Success)
        {
            SetStatus("STT Error: " + req.downloadHandler.text);
            callback("");
            yield break;
        }

        var res = JsonConvert.DeserializeObject<WhisperResponse>(req.downloadHandler.text);
        callback(res.text);
    }

    IEnumerator Chat(string userMessage, System.Action<string> callback)
    {
        var body = new ChatRequest
        {
            model = "gpt-4o-mini",
            messages = new ChatMessage[] {
                new ChatMessage { role = "system",  content = "You are a robot named OuO that accidentally got stuck in the human world and you are trying to go back home. Keep replies under 2 sentences." },
                new ChatMessage { role = "user",    content = userMessage }
            }
        };

        string json = JsonConvert.SerializeObject(body);
        var req = new UnityWebRequest("https://api.openai.com/v1/chat/completions", "POST");
        req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
        req.downloadHandler = new DownloadHandlerBuffer();
        req.SetRequestHeader("Content-Type", "application/json");
        req.SetRequestHeader("Authorization", "Bearer " + apiKey);
        yield return req.SendWebRequest();

        if (req.result != UnityWebRequest.Result.Success)
        {
            SetStatus("Chat Error: " + req.downloadHandler.text);
            callback("");
            yield break;
        }

        var res = JsonConvert.DeserializeObject<ChatResponse>(req.downloadHandler.text);
        callback(res.choices[0].message.content);
    }

    IEnumerator Speak(string text)
    {
        var body = new TTSRequest { model = "tts-1", voice = "echo", input = text };
        string json = JsonConvert.SerializeObject(body);

        var req = new UnityWebRequest("https://api.openai.com/v1/audio/speech", "POST");
        req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
        req.downloadHandler = new DownloadHandlerAudioClip("output.mp3", AudioType.MPEG);
        req.SetRequestHeader("Content-Type", "application/json");
        req.SetRequestHeader("Authorization", "Bearer " + apiKey);
        yield return req.SendWebRequest();

        if (req.result != UnityWebRequest.Result.Success)
        {
            SetStatus("TTS Error: " + req.error);
            yield break;
        }

        audioSource.clip = DownloadHandlerAudioClip.GetContent(req);
        audioSource.Play();
    }
}