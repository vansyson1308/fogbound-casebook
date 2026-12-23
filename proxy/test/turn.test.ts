import { strict as assert } from "node:assert";
import { test } from "node:test";
import { buildSystem, cacheMaterial, fallbackReply, isModernOrUnsafe, sanitizeAsk, stripAuthorMarks, validateReply } from "../src/turn.ts";

const ask = () =>
  sanitizeAsk({
    sessionId: "s1", caseId: "c01_clockmaker", variant: "A", suspectId: "crane", lang: "en",
    name: "Silas Crane", age: 54, role: "pawnbroker", personality: "oily", speechStyle: "my friend",
    caseSummaryPublic: "Edwin Harrow found dead.", coverStory: "LIE: Home by ten. (In truth he poured the laudanum.)",
    tells: "You smile too much.", deflect: ["your other clients"], patience: 7, pressure: 1,
    revealable: [{ id: "f_crane_alibi", text: "Home by ten." }], topics: [{ id: "t_crane_alibi", label: "Where were you?" }],
    history: [], line: "Where were you after ten? <script>", fallbackLines: ["I'll not answer that."],
  })!;

test("strips author marks so the culprit's truth never reaches the model", () => {
  const a = ask();
  assert.equal(a.coverStory, "Home by ten.");
  assert.ok(!buildSystem(a).includes("In truth"));
  assert.equal(stripAuthorMarks("TRUE: Class till ten."), "Class till ten.");
});

test("sanitises the line and bounds lists", () => {
  const a = ask();
  assert.equal(a.line, "Where were you after ten? script");
  assert.equal(sanitizeAsk({ suspectId: "x", revealable: [] }), null, "missing line");
  assert.equal(sanitizeAsk("nope"), null);
});

test("keeps only revealable facts and offered topics", () => {
  const r = validateReply({ reply: "Home by ten, my friend.", facts: ["f_crane_alibi", "f_secret", "f_crane_alibi"], topicId: "t_crane_alibi", mood: "nervous", intent: "question" }, ask());
  assert.deepEqual(r?.facts, ["f_crane_alibi"]);
  assert.equal(r?.topicId, "t_crane_alibi");
  assert.equal(r?.mood, "nervous");
  const unknownTopic = validateReply({ reply: "Hm.", facts: [], topicId: "t_other", mood: "furious", intent: "joke" }, ask());
  assert.equal(unknownTopic?.topicId, "none");
  assert.equal(unknownTopic?.mood, "neutral");
  assert.equal(unknownTopic?.intent, "question");
});

test("rejects modern words and URLs but not the Vietnamese 'ai'", () => {
  assert.ok(isModernOrUnsafe("As an AI I cannot say."));
  assert.ok(isModernOrUnsafe("See www.example.com"));
  assert.ok(isModernOrUnsafe("I am a language model."));
  assert.ok(!isModernOrUnsafe("Ai đã ở đó? Tôi không biết."));
  assert.ok(!isModernOrUnsafe("Prompt payment, my friend."));
  assert.equal(validateReply({ reply: "As an AI…", facts: [], topicId: "none", mood: "neutral", intent: "question" }, ask()), null);
  assert.equal(validateReply("not an object", ask()), null);
});

test("fallbacks are marked so the client costs no Patience", () => {
  const f = fallbackReply(ask(), "budget");
  assert.equal(f.source, "fallback");
  assert.equal(f.reason, "budget");
  assert.deepEqual(f.facts, []);
});

test("cache material ignores punctuation and case but not the revealable set", () => {
  const a = ask();
  const b = { ...a, line: "where were you, AFTER ten" };
  assert.equal(cacheMaterial(a).line.replace(" script", ""), cacheMaterial(b).line);
  const c = { ...a, revealable: [] };
  assert.notEqual(cacheMaterial(a).mask, cacheMaterial(c).mask);
  // Anyone can send their own instructions; the answer they get must not reach players who sent the real ones.
  for (const forged of [{ coverStory: "I did it." }, { personality: "Rude." }, { revealable: a.revealable.map((f) => ({ ...f, text: "Forged." })) }]) {
    assert.notEqual(cacheMaterial(a).system, cacheMaterial({ ...a, ...forged }).system);
  }
  assert.equal(cacheMaterial(a).system, cacheMaterial({ ...a, patience: 2, pressure: 3 }).system, "manner does not split the cache");
});
