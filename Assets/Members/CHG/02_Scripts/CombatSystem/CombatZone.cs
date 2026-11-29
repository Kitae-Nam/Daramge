using CHG._02_Scripts.Player;                                      
using UnityEngine;                                                 

namespace CHG._02_Scripts.CombatSystem                             
{
    [RequireComponent(typeof(Collider))]                           
    public class CombatZone : MonoBehaviour                        
    {
        private ICombatState _combatState;                         
        private bool _isCleared;                                   

        private void OnTriggerEnter(Collider other)                
        {
            if (_isCleared || _combatState != null) return;
            PlayerController player = other.GetComponentInParent<PlayerController>();
            if (player == null) return;

            _combatState = player.GetModule<ICombatState>();
            _combatState?.SetCombat(true);
        }

        public void EndCombat()                                    
        {
            _combatState?.SetCombat(false);
            _combatState = null;
        }

        public void ClearCombat()                                  
        {
            EndCombat();
            _isCleared = true;
        }
    }
}