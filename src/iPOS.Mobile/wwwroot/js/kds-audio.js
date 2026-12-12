window.iPosAudio = (function () {
    let ctx = null;

    function getContext() {
        if (!ctx) {
            const AudioCtx = window.AudioContext || window.webkitAudioContext;
            if (AudioCtx) ctx = new AudioCtx();
        }
        if (ctx && ctx.state === 'suspended') {
            ctx.resume();
        }
        return ctx;
    }

    return {
        playNewOrderChime: function () {
            const audioCtx = getContext();
            if (!audioCtx) return;

            const now = audioCtx.currentTime;
            const notes = [880, 1174.66, 1318.51]; // A5 -> D6 -> E6 pleasant kitchen chime
            notes.forEach((freq, idx) => {
                const osc = audioCtx.createOscillator();
                const gain = audioCtx.createGain();
                osc.type = 'sine';
                osc.frequency.setValueAtTime(freq, now + idx * 0.14);
                gain.gain.setValueAtTime(0.001, now + idx * 0.14);
                gain.gain.exponentialRampToValueAtTime(0.25, now + idx * 0.14 + 0.02);
                gain.gain.exponentialRampToValueAtTime(0.001, now + idx * 0.14 + 0.35);
                osc.connect(gain);
                gain.connect(audioCtx.destination);
                osc.start(now + idx * 0.14);
                osc.stop(now + idx * 0.14 + 0.36);
            });
        }
    };
})();
