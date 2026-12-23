using Fogbound.Core;

namespace Fogbound.Runtime
{
    /// <summary>Localised question/answer text of a transcript entry (stenographer log, Casebook search).</summary>
    public static class TranscriptText
    {
        public static string Question(GameContext ctx, CaseController c, TranscriptEntry e)
        {
            var data = c.Data;
            if (e.Source == TurnSource.Present && e.CardId != null)
            {
                var info = c.Session.Card(e.CardId);
                return ctx.Loc.UiFormat(CaseSession.PresentQuestionKey, info != null ? CardView.CardText(ctx, data.Id, info) : e.CardId);
            }
            if (e.Source == TurnSource.Chip && e.QuestionKey != null)
                return ctx.Loc.Get(data.Id, e.QuestionKey, e.QuestionText);
            // Restored from the cloud: the player's own words never left the old device, the matched question did.
            if (e.QuestionText == null) return e.QuestionKey != null ? ctx.Loc.Get(data.Id, e.QuestionKey, "") : null;
            if (e.Source == TurnSource.IntentMatch || e.Source == TurnSource.ActorTopic)
                return e.QuestionText + "\n" + ctx.Loc.UiFormat("ui.suspect.matched", ctx.Loc.Get(data.Id, e.QuestionKey, ""));
            return e.QuestionText;
        }

        public static string Answer(GameContext ctx, CaseController c, TranscriptEntry e)
        {
            if (e.AnswerKey == null) return e.AnswerText;
            if (e.AnswerKey == CaseSession.SilenceKey)
                return ctx.Loc.UiFormat(e.AnswerKey, ctx.Loc.Get(c.Data.Id, StringKeys.SuspectName(e.Suspect), e.Suspect));
            if (e.AnswerKey.StartsWith("ui.")) return ctx.Loc.Ui(e.AnswerKey);
            return ctx.Loc.Get(c.Data.Id, e.AnswerKey, e.AnswerText);
        }
    }
}
