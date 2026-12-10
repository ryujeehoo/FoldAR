"""효과음을 코드로 합성해서 WAV로 저장한다 (저작권 걱정 없는 직접 만든 소리).

실행: python Sim/make_sounds.py Assets/Resources/Sounds
"""
import math
import os
import struct
import sys
import wave

RATE = 44100


def tone(freq, dur, vol=0.5, shape='sine', attack=0.005, decay=None, slide=0.0):
    """freq에서 freq + slide까지 미끄러지는 음 하나 (감쇠 포함)."""
    n = int(RATE * dur)
    out = []
    phase = 0.0
    decay = decay or dur
    for i in range(n):
        t = i / RATE
        f = freq + slide * (t / dur)
        phase += 2 * math.pi * f / RATE
        if shape == 'sine':
            s = math.sin(phase)
        elif shape == 'tri':
            s = 2 / math.pi * math.asin(math.sin(phase))
        else:  # 부드러운 사각파
            s = math.tanh(3 * math.sin(phase))
        env = min(1.0, t / attack) * math.exp(-t / decay * 4)
        out.append(s * env * vol)
    return out


def mix(*tracks, offsets=None):
    offsets = offsets or [0.0] * len(tracks)
    length = max(int(o * RATE) + len(t) for t, o in zip(tracks, offsets))
    out = [0.0] * length
    for t, o in zip(tracks, offsets):
        start = int(o * RATE)
        for i, s in enumerate(t):
            out[start + i] += s
    return out


def save(path, samples):
    peak = max(1e-6, max(abs(s) for s in samples))
    scale = min(1.0, 0.9 / peak)
    with wave.open(path, 'w') as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes(b''.join(struct.pack('<h', int(s * scale * 32767)) for s in samples))


def main(out_dir):
    os.makedirs(out_dir, exist_ok=True)
    sounds = {
        # 버튼 톡
        'tap': tone(880, 0.06, 0.5, 'sine', decay=0.05),
        # 책상에 놓기: 퐁
        'pop': tone(520, 0.18, 0.6, 'sine', decay=0.12, slide=260),
        # 면 하나 접힘: 짧고 부드러운 딸깍
        'fold': mix(tone(1200, 0.035, 0.35, 'tri', decay=0.02), tone(600, 0.05, 0.25, 'sine', decay=0.04)),
        # 정답: 도-미-솔 띵동
        'correct': mix(tone(523, 0.35, 0.5, 'sine'), tone(659, 0.35, 0.5, 'sine'), tone(784, 0.6, 0.55, 'sine'),
                       offsets=[0.0, 0.09, 0.18]),
        # 오답: 아이가 기죽지 않게 부드러운 "음?" (닌텐도 말랑말랑 두뇌학원 개발 인터뷰: 오답 소리를 덜 부정적으로 다듬음)
        'wrong': mix(tone(392, 0.16, 0.28, 'sine', decay=0.14), tone(440, 0.26, 0.3, 'sine', decay=0.22),
                     offsets=[0.0, 0.13]),
        # 힌트: 반짝 두 음
        'hint': mix(tone(988, 0.16, 0.3, 'sine', decay=0.12), tone(1319, 0.24, 0.3, 'sine', decay=0.18),
                    offsets=[0.0, 0.08]),
        # 조각이 딱 맞음: 나무 딸깍 + 퐁 (연속으로 맞추면 앱에서 음높이를 올림)
        'snap': mix(tone(1600, 0.03, 0.35, 'tri', decay=0.015), tone(660, 0.16, 0.5, 'sine', decay=0.1, slide=180),
                    offsets=[0.0, 0.01]),
        # 단계 완성: 정답보다 길고 신나는 팡파르 (도-미-솔-도 + 화음)
        'clear': mix(tone(523, 0.18, 0.4, 'square', decay=0.15), tone(659, 0.18, 0.4, 'square', decay=0.15),
                     tone(784, 0.18, 0.4, 'square', decay=0.15), tone(1047, 0.7, 0.45, 'sine'),
                     tone(784, 0.7, 0.3, 'sine'), tone(659, 0.7, 0.25, 'sine'),
                     offsets=[0.0, 0.11, 0.22, 0.33, 0.33, 0.33]),
        # 별 반짝: 높은 음 빠르게 올라가기
        'star': mix(*[tone(f, 0.25, 0.3, 'sine', decay=0.15) for f in (1319, 1568, 1976, 2349)],
                    offsets=[0.0, 0.05, 0.1, 0.15]),
        # 큐브 줄 돌리기: 드르륵 짧게
        'turn': mix(tone(300, 0.08, 0.35, 'square', decay=0.05), tone(450, 0.06, 0.25, 'tri', decay=0.04), offsets=[0.0, 0.04]),
    }
    for name, samples in sounds.items():
        save(os.path.join(out_dir, name + '.wav'), samples)
        print(name, round(len(samples) / RATE, 2), 's')


if __name__ == '__main__':
    main(sys.argv[1])
