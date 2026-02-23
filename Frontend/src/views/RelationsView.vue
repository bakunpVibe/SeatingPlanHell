<template>
  <div class="view-container">
    <div class="header">
      <h2>Macierz Konfliktów 💔</h2>
      <p class="subtitle">Definiuj relacje i animozje między swoimi gośćmi</p>
    </div>

    <div class="glass-panel relations-form">
      <select v-model="newRelation.guest1Id" class="custom-select">
        <option value="" disabled>Wybierz gościa...</option>
        <option v-for="g in guests" :key="g.id" :value="g.id">{{ g.name }}</option>
      </select>
      
      <select v-model="newRelation.relationType" class="custom-select type-select">
        <option value="conflict">Śmiertelny Wróg 🔴</option>
        <option value="ex">Byli Partnerzy 🟠</option>
        <option value="family_drama">Kłótnia o spadek 🟡</option>
        <option value="love">Para / Razem 🟢</option>
      </select>

      <select v-model="newRelation.guest2Id" class="custom-select">
        <option value="" disabled>Wybierz gościa...</option>
        <option v-for="g in guests" :key="g.id" :value="g.id">{{ g.name }}</option>
      </select>
      
      <button class="btn-primary" @click="addRelation">Zapisz</button>
    </div>

    <div class="relations-list">
      <div v-for="rel in relations" :key="rel.id" class="relation-card glass-panel">
        <div class="rel-info">
          <span class="guest-name">{{ getGuestName(rel.guest1Id) }}</span>
          <span :class="['rel-tag', rel.relationType]">
            {{ typeLabels[rel.relationType].label }} {{ typeLabels[rel.relationType].emoji }}
          </span>
          <span class="guest-name">{{ getGuestName(rel.guest2Id) }}</span>
        </div>
        <button class="btn-ghost remove-btn" @click="removeRelation(rel.id)">✖</button>
      </div>

      <div v-if="relations.length === 0" class="empty-state">
        Brak wprowadzonych relacji. Wszyscy się kochają!
      </div>
    </div>
  </div>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import axios from 'axios'

const guests = ref([])
const relations = ref([])
const newRelation = ref({ guest1Id: '', guest2Id: '', relationType: 'conflict' })

const typeLabels = {
  'conflict': { label: 'Śmiertelny Wróg', emoji: '🔴' },
  'ex': { label: 'Byli Partnerzy', emoji: '🟠' },
  'family_drama': { label: 'Dramat', emoji: '🟡' },
  'love': { label: 'Para/Razem', emoji: '🟢' }
}

const fetchData = async () => {
  const [gRes, rRes] = await Promise.all([
    axios.get('/api/guests'),
    axios.get('/api/relations')
  ])
  guests.value = gRes.data
  relations.value = rRes.data
}

const getGuestName = (id) => guests.value.find(g => g.id === id)?.name || 'Nieznany'

const addRelation = async () => {
  if (!newRelation.value.guest1Id || !newRelation.value.guest2Id) return
  if (newRelation.value.guest1Id === newRelation.value.guest2Id) {
    alert("Wybierz dwie RÓŻNE osoby.")
    return
  }
  
  try {
    const { data } = await axios.post('/api/relations', newRelation.value)
    relations.value.push(data)
    newRelation.value.guest1Id = ''
    newRelation.value.guest2Id = ''
  } catch(e) {
    alert("Błąd: prawdopodobnie relacja już istnieje.")
  }
}

const removeRelation = async (id) => {
  await axios.delete(`/api/relations/${id}`)
  relations.value = relations.value.filter(r => r.id !== id)
}

onMounted(fetchData)
</script>

<style scoped>
.view-container {
  display: flex;
  flex-direction: column;
  gap: 2rem;
  max-width: 900px;
  width: 100%;
  margin: 0 auto;
}
.header h2 {
  font-size: 2.2rem;
  color: var(--status-red);
  margin-bottom: 0.5rem;
}
.subtitle { color: var(--text-muted); }

.relations-form {
  display: grid;
  grid-template-columns: 1fr 1fr 1fr auto;
  gap: 1rem;
  padding: 1.5rem;
}

.custom-select {
  padding: 0.8rem 1rem;
  background: rgba(0,0,0,0.6);
  border: 1px solid rgba(255,255,255,0.1);
  color: #fff;
  border-radius: 8px;
  font-family: var(--font-ui);
  width: 100%;
  outline: none;
}
.custom-select:focus { border-color: var(--accent-gold); }

.relations-list {
  display: flex;
  flex-direction: column;
  gap: 1rem;
}

.relation-card {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 1.2rem;
}

.rel-info {
  display: flex;
  align-items: center;
  gap: 1.5rem;
  font-weight: 500;
}

.guest-name { flex: 1; min-width: 150px; }

.rel-tag {
  padding: 0.4rem 0.8rem;
  border-radius: 8px;
  font-size: 0.85rem;
  font-weight: 600;
  text-align: center;
  min-width: 160px;
}
.rel-tag.conflict { background: rgba(255, 77, 77, 0.15); border: 1px solid var(--status-red); color: var(--status-red); }
.rel-tag.ex { background: rgba(255, 153, 51, 0.15); border: 1px solid var(--status-orange); color: var(--status-orange); }
.rel-tag.family_drama { background: rgba(255, 204, 0, 0.15); border: 1px solid var(--status-yellow); color: var(--status-yellow); }
.rel-tag.love { background: rgba(51, 204, 102, 0.15); border: 1px solid var(--status-green); color: var(--status-green); }

.remove-btn:hover { color: var(--status-red); }

.empty-state {
  text-align: center;
  color: var(--text-muted);
  padding: 3rem;
  font-style: italic;
}
</style>
