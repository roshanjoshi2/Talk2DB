// Talk2DB — chat screen: prompt input, message rendering and voice (speech-to-text) input.
(function () {
    "use strict";

    var form = document.getElementById("chatForm");
    var input = document.getElementById("promptInput");
    var sendBtn = document.getElementById("sendBtn");
    var micBtn = document.getElementById("micBtn");
    var micHint = document.getElementById("micHint");
    var messages = document.getElementById("chatMessages");
    var emptyState = document.getElementById("chatEmpty");
    var clearBtn = document.getElementById("clearChat");
    var voiceBanner = document.getElementById("voiceBanner");
    var voiceBannerText = document.getElementById("voiceBannerText");

    // ---------- composer ----------

    function autoGrow() {
        input.style.height = "auto";
        input.style.height = Math.min(input.scrollHeight, 160) + "px";
        sendBtn.disabled = input.value.trim().length === 0;
    }

    input.addEventListener("input", autoGrow);

    input.addEventListener("keydown", function (e) {
        if (e.key === "Enter" && !e.shiftKey) {
            e.preventDefault();
            form.requestSubmit();
        }
    });

    document.querySelectorAll(".suggestion").forEach(function (btn) {
        btn.addEventListener("click", function () {
            input.value = btn.dataset.prompt;
            autoGrow();
            form.requestSubmit();
        });
    });

    clearBtn.addEventListener("click", function () {
        history.length = 0;
        messages.querySelectorAll(".message, .typing-row, .chat-notice").forEach(function (el) { el.remove(); });
        if (emptyState) {
            emptyState.hidden = false;
            messages.appendChild(emptyState);
        }
    });

    // ---------- messages ----------

    // The query endpoint is stateless, so the page keeps the transcript and replays it
    // with every request.
    var history = [];

    function addMessage(role, text) {
        if (emptyState) { emptyState.hidden = true; }

        var wrap = document.createElement("div");
        wrap.className = "message " + role;

        var avatar = document.createElement("span");
        avatar.className = "message-avatar";
        avatar.textContent = role === "user" ? "You" : "T2";

        var bubble = document.createElement("div");
        bubble.className = "message-bubble";
        bubble.textContent = text;

        wrap.appendChild(avatar);
        wrap.appendChild(bubble);
        messages.appendChild(wrap);
        scrollToBottom();
        return wrap;
    }

    function showTyping() {
        var wrap = document.createElement("div");
        wrap.className = "message bot typing-row";
        wrap.innerHTML =
            '<span class="message-avatar">T2</span>' +
            '<div class="message-bubble typing"><i></i><i></i><i></i></div>';
        messages.appendChild(wrap);
        scrollToBottom();
        return wrap;
    }

    function scrollToBottom() {
        messages.scrollTop = messages.scrollHeight;
    }

    form.addEventListener("submit", function (e) {
        e.preventDefault();
        var text = input.value.trim();
        if (!text) { return; }

        addMessage("user", text);
        input.value = "";
        autoGrow();
        stopListening();

        sendPrompt(text);
    });

    // Sends the prompt to the assistant, which reads and edits the product database
    // through Claude's tool calling and answers in plain language.
    function sendPrompt(text) {
        var typing = showTyping();
        var sent = history.slice();

        sendBtn.disabled = true;

        fetch("/chat/send", {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({ message: text, history: sent })
        }).then(function (response) {
            return response.json().then(function (body) {
                if (!response.ok) { throw new Error(body.error || "Request failed."); }
                return body;
            });
        }).then(function (body) {
            typing.remove();
            addMessage("bot", body.reply);

            history.push({ role: "user", text: text });
            history.push({ role: "assistant", text: body.reply });

            if (body.dataChanged) {
                addNotice("The product data was updated.");
            }
        }).catch(function (err) {
            typing.remove();
            addMessage("bot", err.message || "Something went wrong. Please try again.");
        }).finally(function () {
            autoGrow();
            input.focus();
        });
    }

    function addNotice(text) {
        var notice = document.createElement("p");
        notice.className = "chat-notice";
        notice.textContent = text;
        messages.appendChild(notice);
        scrollToBottom();
    }

    // ---------- voice input (Web Speech API) ----------

    var SpeechRecognition = window.SpeechRecognition || window.webkitSpeechRecognition;
    var recognition = null;
    var listening = false;   // a recognition session is currently open
    var wantListening = false;   // the user has the mic switched on
    var baseText = "";       // text that was already in the box when the mic started
    var finalText = "";      // phrases the engine has finalised this session
    var hintTimer = null;

    function showHint(text) {
        micHint.textContent = text;
        clearTimeout(hintTimer);
        if (text) { hintTimer = setTimeout(function () { micHint.textContent = ""; }, 5000); }
    }

    function setMicState(on) {
        micBtn.classList.toggle("listening", on);
        micBtn.setAttribute("aria-label", on ? "Stop voice input" : "Start voice input");
        voiceBanner.hidden = !on;
    }

    if (!SpeechRecognition) {
        micBtn.disabled = true;
        micBtn.title = "Voice input is not supported in this browser";
        micHint.textContent = "Voice input needs Chrome or Edge";
    } else {
        recognition = new SpeechRecognition();
        // Chrome's speech service wants a full BCP-47 tag; the bare "en" from
        // <html lang> is rejected on some builds.
        recognition.lang = "en-US";
        // Keep the session open so a pause between sentences does not end dictation.
        recognition.continuous = true;
        recognition.interimResults = true;

        recognition.addEventListener("start", function () {
            listening = true;
            setMicState(true);
            voiceBannerText.textContent = "Listening…";
        });

        recognition.addEventListener("result", function (e) {
            var interim = "";
            for (var i = e.resultIndex; i < e.results.length; i++) {
                var chunk = e.results[i][0].transcript;
                if (e.results[i].isFinal) {
                    finalText += chunk;
                } else {
                    interim += chunk;
                }
            }
            input.value = baseText + finalText + interim;
            autoGrow();
        });

        recognition.addEventListener("error", function (e) {
            var messagesByError = {
                "not-allowed": "Microphone access was blocked. Allow it via the padlock icon in the address bar.",
                "service-not-allowed": "Microphone access was blocked. Allow it via the padlock icon in the address bar.",
                "no-speech": "No speech detected — still listening.",
                "audio-capture": "No microphone found.",
                "network": "Speech service unreachable. Check your internet connection."
            };
            showHint(messagesByError[e.error] || "Voice input error: " + e.error);

            // Only a no-speech timeout is worth recovering from; anything else
            // means another attempt would fail the same way.
            if (e.error !== "no-speech") { wantListening = false; }
        });

        recognition.addEventListener("end", function () {
            listening = false;

            // Chrome ends the session on its own after a silence even when
            // continuous is set — restart while the user still wants the mic on.
            if (wantListening) {
                baseText = input.value ? input.value.replace(/\s+$/, "") + " " : "";
                finalText = "";
                try {
                    recognition.start();
                    return;
                } catch (err) {
                    wantListening = false;
                }
            }

            setMicState(false);
            autoGrow();
            input.focus();
        });

        micBtn.addEventListener("click", function () {
            if (wantListening) {
                stopListening();
                return;
            }

            // Ask for the microphone up front: without this the failure mode for a
            // blocked or missing device is a mic button that simply does nothing.
            requestMic().then(function () {
                wantListening = true;
                baseText = input.value ? input.value.replace(/\s+$/, "") + " " : "";
                finalText = "";
                showHint("");
                try {
                    recognition.start();
                } catch (err) {
                    // start() throws if a session is already active — ignore.
                }
            }).catch(function (err) {
                wantListening = false;
                setMicState(false);
                showHint(err.message);
            });
        });
    }

    function requestMic() {
        if (!navigator.mediaDevices || !navigator.mediaDevices.getUserMedia) {
            return Promise.reject(new Error(
                window.isSecureContext
                    ? "This browser cannot access the microphone."
                    : "Voice input needs https (or localhost)."));
        }

        return navigator.mediaDevices.getUserMedia({ audio: true }).then(function (stream) {
            // The permission is what we were after; Web Speech opens its own stream.
            stream.getTracks().forEach(function (track) { track.stop(); });
        }, function (err) {
            throw new Error(err && err.name === "NotFoundError"
                ? "No microphone found."
                : "Microphone access was blocked. Allow it via the padlock icon in the address bar.");
        });
    }

    function stopListening() {
        wantListening = false;
        if (recognition && listening) {
            recognition.stop();
        } else {
            setMicState(false);
        }
    }

    autoGrow();
    input.focus();
})();
