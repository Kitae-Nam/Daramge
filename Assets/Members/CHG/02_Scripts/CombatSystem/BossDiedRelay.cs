using Daramge.Bosses.Members.CWH.SCRIPTS.Bosses.Runtime.Common.Health; 
using UnityEngine;                                                      
using UnityEngine.Events;                                               

namespace CHG._02_Scripts.CombatSystem                                  
{
    public class BossDiedRelay : MonoBehaviour                          
    {
        [SerializeField] private BossHealth bossHealth;                 
        [SerializeField] private UnityEvent onBossDied;                 

        private void Awake()                                            
        {
            Debug.Assert(bossHealth != null, $"boss health is null : {gameObject.name}");
            bossHealth.Died += HandleBossDied;
        }

        private void OnDestroy()                                        
        {
            if (bossHealth != null)
                bossHealth.Died -= HandleBossDied;
        }

        private void HandleBossDied() => onBossDied?.Invoke();          
    }
}