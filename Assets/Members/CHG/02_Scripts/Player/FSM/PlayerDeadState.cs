using CHG._02_Scripts.CombatSystem;
using UnityEngine;

namespace CHG._02_Scripts.Player.FSM
{
    public class PlayerDeadState : AbstractPlayerState
    {
        private readonly ISkillModule _skillModule;
        
        public PlayerDeadState(Agent.Agent agent, int stateClipHash) : base(agent, stateClipHash)
        {
            _skillModule = agent.GetModule<ISkillModule>();
        }

        public override void Enter(float transitionDuration, int layerIndex = 0)
        {
            _skillModule?.StopSkillIfNotFinished();
            base.Enter(transitionDuration, layerIndex);
            controlMovement.SetMovementDirection(Vector2.zero);
        }
    }
}