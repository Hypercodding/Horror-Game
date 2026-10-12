# 22 — IP, Licensing & AI-Rights Risk

**Stage:** 25 · **Date:** 2026-10-06 · **Gate:** 🟡 project rules; 🔴 trademark filing and legal review
**NOT LEGAL ADVICE.** A qualified lawyer should review this before launch.
**Full evidence:** `raw/stage_monetization_legal.md` Part B, including a 20-row risk table and 25 proposed rules. The brief also asked for `IP_AND_LICENSING_RISK.md`; this file covers both.

## 1. Key findings
| Topic | Finding | Label |
|---|---|---|
| Copyright in AI output (US) | Protected only where a human contributed enough creative expression. **"Mere prompts" do not qualify** (Copyright Office, Jan 2025). *Thaler v. Perlmutter*: the Supreme Court refused to hear it on **2026-03-02** | FACT |
| UK | Its March 2026 report **proposes removing** protection for computer-generated works | FACT |
| EU AI Act Art. 50 | In force since 2026-08-02. You are a *deployer*; fictional monsters aren't deepfakes. Exposure is low **unless** you add AI that runs during play (LLM dialogue, voice cloning) | FACT / INFERENCE |
| Meshy | Free tier: **Meshy owns** the output (CC BY). Paid: you own it. **Trains on your data** unless you're on Enterprise. **You indemnify Meshy** | FACT |
| Tripo | Terms page blocked (403). **Verify by hand** | Evidence insufficient |
| Hunyuan3D | **Excludes the EU, UK and South Korea**; needs a licence above 1M monthly users. **Don't ship its outputs** | FACT |
| Stability models | Free below $1M revenue | FACT |
| ElevenLabs (voice) | **Free tier is non-commercial only** | FACT |
| AI music | Suno: UMG and Sony are still suing (Sept 2026). Udio has pivoted. **Use human-made or properly licensed music** | FACT |
| Sound libraries | Sonniss GDC bundle: commercial use, no attribution needed, no AI training. Freesound: **CC BY-NC means no commercial use** | FACT |
| Marketplaces | Unity Asset Store, TurboSquid and CGTrader allow use in games **embedded in your build**, with **no AI training**. Fab terms couldn't be fetched | FACT / Evidence insufficient |
| SCP content | CC BY-SA, so anything derived from it **must be share-alike**. The SCP-173 image is barred from commercial use | FACT |
| Game mechanics | **Mechanics aren't protected; expression is** (*Tetris v. Xio*, 2012; *Spry Fox v. 6waves*, 2012) | FACT |
| Code licences | **GPL can force your whole game open source.** LGPL with static linking (iOS) is risky | FACT (secondary) |
| Store AI disclosure | Steam requires disclosure of shipped AI content. Apple requires opt-in before sharing personal data with third-party AI. Google's policy covers AI generation that runs during play | FACT |
| Children | **COPPA amendments** apply (compliance from about April 2026): voice counts as personal or biometric data. GDPR requires parental consent under 13–16 | FACT |
| Voice-chat law | UK Online Safety Act duties apply to games with chat. EU DSA. **PEGI: chat without mute, block or moderation means PEGI 18** | FACT |
| **"Hollow Laws" trademark** | **No match in USPTO, on the App Store, Google Play or Steam. Domains appear unregistered.** "HOLLOW" is a crowded term in games (Hollow Knight and others). EU and UK searches couldn't be run | FACT (quick search, not clearance) |

## 2. Concept-specific rulings (INFERENCE, needs legal confirmation)
- **"Moves only when unobserved" Law:** the mechanic is free to use. **Never** use SCP names, text or numbering, the SCP-173 look, or Weeping Angel imagery.
- **"Mimics the last voice it heard" Law:** **never AI-clone players' voices**. That would mean making digital replicas of real people, possibly minors. Safer options:
  - (a) a short, distorted, **opt-in** replay of a player's own transmitted clip, kept only in memory and never stored
  - (b) generic pre-made lines
  - (c) mimicking pings instead of voice
- **The deduction UI** must not look like Phasmophobia's journal grid or ghost list.

## 3. Project rules (proposed, 🟡)
1. **A provenance log for every shipped asset:** tool, plan tier, date, prompt or input, input licence, hashes, a snapshot of the terms, and human edits with hours spent.
2. **Ship only output from paid plans.** Never from free tiers.
3. **Never ship Hunyuan3D output** without written legal clearance.
4. **Feed AI tools only inputs you own or that are CC0.** No franchise or artist names. No competitor screenshots.
5. **Every hero asset gets substantial human work,** and that work is logged. This strengthens your copyright and reduces backlash.
6. Run a **similarity check** before locking any asset.
7. **No AI voice clones of real people.**
8. **Disclose honestly** (credits, store FAQ, Steam survey). Never claim "no AI".
9. **No NC, SA, ND or Sampling+ licensed assets.** Keep an attribution ledger for CC BY.
10. **A licence scanner in CI** that blocks GPL and AGPL. LGPL only with a written plan.
11. **No paid randomness, no ads during play, no pay-to-win, no expiring offers, no streak penalties.**
12. **Voice chat:** off by default with strangers; mute, block and report; proximity only; pings. **A neutral age gate**; under-13s get no voice and no free text. **Never store voice on servers.**
13. A one-page **UK Online Safety Act risk assessment**, updated with each major feature.
14. **Brand:** register the domains and social handles now (cheap and reversible). Run EU and UK trademark searches plus a professional clearance before spending on marketing. Avoid any resemblance to Hollow Knight's trade dress.

## 4. Things to verify by hand (couldn't be fetched)
- Tripo, Midjourney, OpenAI image, Adobe Firefly and Fab terms.
- The Unreal EULA's royalty wording.
- The Tennessee ELVIS Act.
- The Supreme Court's *Apple v. Epic* certiorari.
- The EU Digital Omnibus's effect on Art. 50.
- EUIPO, UKIPO and WIPO searches.
- Ofcom's guidance for small services.
