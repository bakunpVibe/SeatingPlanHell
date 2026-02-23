<template>
  <div class="view-container">
    <div class="header">
      <h2>Lista Gości</h2>
      <p class="subtitle">Zarządzaj swoimi gośćmi i numerami telefonów</p>
    </div>

    <div class="add-guest-form glass-panel">
      <input type="text" v-model="newGuest.name" placeholder="Imię i nazwisko" @keyup.enter="addGuest" />
      <input type="text" v-model="newGuest.phoneNumber" placeholder="Numer telefonu (opcjonalnie)" @keyup.enter="addGuest" />
      <button class="btn-primary" @click="addGuest">Dodaj Gościa</button>
    </div>

    <div class="guests-list">
      <div v-for="guest in guests" :key="guest.id" class="guest-card glass-panel">
        <div class="guest-info">
          <h3>{{ guest.name }}</h3>
          <span class="phone">{{ guest.phoneNumber || 'Brak numeru' }}</span>
        </div>
        <button class="btn-ghost remove-btn" @click="removeGuest(guest.id)">✖</button>
      </div>
      <div v-if="guests.length === 0" class="empty-state">
        Brak gości. Czas kogoś zaprosić.
      </div>
    </div>
  </div>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import axios from 'axios'

const guests = ref([])
const newGuest = ref({ name: '', phoneNumber: '' })

const fetchGuests = async () => {
  const { data } = await axios.get('/api/guests')
  guests.value = data
}

const addGuest = async () => {
  if (!newGuest.value.name) return
  const { data } = await axios.post('/api/guests', newGuest.value)
  guests.value.push(data)
  newGuest.value = { name: '', phoneNumber: '' }
}

const removeGuest = async (id) => {
  await axios.delete(`/api/guests/${id}`)
  guests.value = guests.value.filter(g => g.id !== id)
}

onMounted(fetchGuests)
</script>

<style scoped>
.view-container {
  display: flex;
  flex-direction: column;
  gap: 2rem;
  max-width: 800px;
  width: 100%;
  margin: 0 auto;
}
.header h2 {
  font-size: 2.2rem;
  color: var(--accent-gold);
  margin-bottom: 0.5rem;
}
.subtitle {
  color: var(--text-muted);
}
.add-guest-form {
  display: flex;
  gap: 1rem;
  padding: 1.5rem;
}
input {
  flex: 1;
  padding: 0.8rem 1rem;
  background: rgba(0, 0, 0, 0.3);
  border: 1px solid rgba(255, 255, 255, 0.1);
  border-radius: 8px;
  color: var(--text-main);
  font-family: var(--font-ui);
  outline: none;
}
input:focus {
  border-color: var(--accent-gold);
}
.guests-list {
  display: flex;
  flex-direction: column;
  gap: 1rem;
}
.guest-card {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 1rem 1.5rem;
  transition: var(--transition);
}
.guest-card:hover {
  border-color: rgba(201, 168, 76, 0.4);
}
.guest-info h3 {
  font-family: var(--font-ui);
  font-weight: 500;
  font-size: 1.1rem;
  margin-bottom: 0.3rem;
}
.phone {
  font-size: 0.85rem;
  color: var(--text-muted);
}
.remove-btn:hover {
  color: var(--status-red);
}
.empty-state {
  text-align: center;
  color: var(--text-muted);
  padding: 3rem;
  font-style: italic;
}
</style>
