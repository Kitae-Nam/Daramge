using System;
using Unity.Behavior;
using UnityEngine;

namespace NKT.Enemy.BT.Conditions
{
    [Serializable, Unity.Properties.GeneratePropertyBag]
    [Condition(name: "SkillCooldown", story: "[Enemy] [SkillNumber] is on cooldown", category: "Conditions", id: "1615d1215763ddc4e0a489dac10672b7")]
    public partial class SkillCooldownCondition : Condition
    {
        [SerializeReference] public BlackboardVariable<AbstractEnemy> Enemy;
        [SerializeReference] public BlackboardVariable<int> SkillNumber;

        public override bool IsTrue()
            => Enemy.Value != null && Enemy.Value.SkillModule != null
                                   && Enemy.Value.SkillModule.IsOnCooldown(SkillNumber.Value);
    }
}