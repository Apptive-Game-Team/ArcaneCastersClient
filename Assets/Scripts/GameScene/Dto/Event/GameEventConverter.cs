using System;
using System.Collections.Generic;
using Global.Serialization;

namespace GameScene.Dto.Event
{
    public sealed class GameEventConverter : JsonSubtypeConverter<GameEvent>
    {
        private static readonly IReadOnlyDictionary<string, Type> Subtypes = new Dictionary<string, Type>
        {
            { "hit", typeof(HitEvent) },
            { "bubblePop", typeof(BubblePopEvent) },
            { "shock", typeof(ShockEvent) },
            { "summonAttack", typeof(SummonAttackEvent) },
            { VineWitchCastEvent.CastType, typeof(VineWitchCastEvent) },
            { VineWitchCastEvent.FanType, typeof(VineWitchCastEvent) }
        };

        public GameEventConverter() : base("type", Subtypes)
        {
        }
    }
}
