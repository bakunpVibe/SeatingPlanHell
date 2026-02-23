<template>
  <div class="view-container">
    <div class="seating-layout">
      
      <!-- Left sidebar: the unseated guests -->
      <div class="guests-pool glass-panel" @dragover.prevent @drop="dropToPool($event)">
        <div class="pool-header">
          <h3>Oczekujący Goście</h3>
          <span class="badge">{{ unseatedGuests.length }}</span>
        </div>
        <div class="guests-list">
          <div 
            v-for="guest in unseatedGuests" 
            :key="guest.id"
            class="guest-item"
            draggable="true"
            @dragstart="startDragGuest(guest, $event)"
          >
            {{ guest.name }}
          </div>
          <div v-if="unseatedGuests.length === 0" class="empty-state">Wszyscy posadzeni 🎉</div>
        </div>
      </div>

      <!-- Main center: the interactive hall with tables & seats -->
      <div class="hall-view glass-panel">
        <div class="hall-header">
          <h2>Planowanie Miejsc</h2>
          <button class="btn-chaos pulse-effect" @click="triggerChaos">🔥 Chaos Mode V2</button>
        </div>
        <div class="hall-canvas">
          <div 
            v-for="table in tables" 
            :key="table.id"
            class="table-widget"
            :class="[`shape-${table.shape}`, `type-${table.type}`]"
            :style="{ 
              left: table.x + 'px', 
              top: table.y + 'px',
              width: table.width + 'px',
              height: table.height + 'px',
              transform: `rotate(${table.rotation}deg)` 
            }"
          >
            <div class="table-info">{{ table.name }}</div>

            <!-- Seat spots around the Guest Tables only -->
            <template v-if="table.type === 'GuestTable'">
              <div 
                v-for="seat in table.seats" 
                :key="seat.id"
                class="seat-spot"
                :class="{ 'occupied': seat.guestId }"
                :style="getSeatStyle(seat)"
                @dragover.prevent
                @drop.stop="dropToSeat(table.id, seat.seatIndex, $event)"
              >
                <!-- Because the table handles rotation, the seats inside will also rotate.
                     We have to counter-rotate the content of the seat so text isn't upside down. -->
                <div 
                  v-if="seat.guestId"
                  class="seated-guest"
                  draggable="true"
                  @dragstart="startDragGuest(getGuestById(seat.guestId), $event)"
                  :title="getGuestById(seat.guestId)?.name"
                  :style="{ transform: `rotate(${-table.rotation}deg)` }"
                >
                  {{ getInitials(getGuestById(seat.guestId)?.name) }}
                </div>
              </div>
            </template>
          </div>
        </div>
      </div>

      <!-- Right sidebar: active conflicts -->
      <div class="monitor-panel glass-panel">
        <div class="monitor-header">
          <h3>Monitor Konfliktów</h3>
          <div class="pulse-indicator" :class="globalStatus"></div>
        </div>
        <div class="warnings-list">
          <div v-if="conflicts.length === 0" class="empty-state">
            <span class="emoji">🥂</span>
            <p>Brak problemów przy stołach. Wszystko gra.</p>
          </div>
          <div 
            v-for="(w, idx) in conflicts" 
            :key="idx"
            class="warning-card"
            :class="'type-' + w.type"
          >
            <div class="warning-title">{{ w.title }}</div>
            <div class="warning-desc">{{ w.desc }}</div>
          </div>
        </div>
      </div>

    </div>
  </div>
</template>

<script setup>
import { ref, computed, onMounted, onUnmounted, watch } from 'vue'
import axios from 'axios'
import { useHallStore } from '../stores/hall'

const hallStore = useHallStore()
const guests = ref([])
const tables = ref([])
const conflicts = ref([])

let pollInterval = null

const fetchData = async () => {
  if (!hallStore.activeHallId) {
    tables.value = []
    conflicts.value = []
    return
  }

  const [gRes, tRes, cRes] = await Promise.all([
    axios.get('/api/guests'),
    axios.get(`/api/tables?hallId=${hallStore.activeHallId}`),
    axios.get(`/api/seating/conflicts?hallId=${hallStore.activeHallId}`)
  ])
  guests.value = gRes.data
  tables.value = tRes.data
  conflicts.value = cRes.data
}

watch(() => hallStore.activeHallId, fetchData)

onMounted(() => {
  fetchData()
  pollInterval = setInterval(fetchData, 2000)
})

onUnmounted(() => {
  clearInterval(pollInterval)
})

const unseatedGuests = computed(() => {
  const seatedIds = new Set()
  tables.value.forEach(t => {
    if (t.seats) {
      t.seats.forEach(s => {
        if (s.guestId) seatedIds.add(s.guestId)
      })
    }
  })
  return guests.value.filter(g => !seatedIds.has(g.id))
})

const globalStatus = computed(() => {
  if (conflicts.value.some(c => c.type === 'danger')) return 'status-danger'
  if (conflicts.value.some(c => c.type === 'warning')) return 'status-warning'
  return 'status-ok'
})

const getGuestById = (id) => guests.value.find(g => g.id === id)
const getInitials = (name) => {
  if (!name) return ''
  return name.split(' ').map(n => n[0]).join('').substring(0, 2).toUpperCase()
}

// Geometry mapping from DB coordinates
const getSeatStyle = (seat) => {
  return { 
    left: `calc(50% + ${seat.relativeX}px)`, 
    top: `calc(50% + ${seat.relativeY}px)`, 
    transform: 'translate(-50%, -50%)' 
  }
}

const startDragGuest = (guest, event) => {
  event.dataTransfer.setData('guestId', guest.id)
  event.dataTransfer.effectAllowed = 'move'
}

const dropToSeat = async (tableId, seatIndex, event) => {
  const guestId = parseInt(event.dataTransfer.getData('guestId'))
  if (!guestId) return
  await axios.post('/api/seating/assign', { tableId, seatIndex, guestId })
  fetchData()
}

const dropToPool = async (event) => {
  const guestId = parseInt(event.dataTransfer.getData('guestId'))
  if (!guestId) return

  let currentTable = null
  let currentSeatIdx = null
  
  tables.value.forEach(t => {
    if (t.seats) {
      t.seats.forEach(s => {
        if (s.guestId === guestId) {
          currentTable = t.id
          currentSeatIdx = s.seatIndex
        }
      })
    }
  })

  if (currentTable) {
    await axios.post('/api/seating/assign', { tableId: currentTable, seatIndex: currentSeatIdx, guestId: null })
    fetchData()
  }
}

const triggerChaos = async () => {
  if (!hallStore.activeHallId) return
  await axios.post(`/api/seating/chaos-mode?hallId=${hallStore.activeHallId}`)
  document.querySelector('.hall-view').classList.add('chaos-animation')
  setTimeout(() => document.querySelector('.hall-view').classList.remove('chaos-animation'), 500)
  fetchData()
}
</script>

<style scoped>
.view-container { height: 100%; }
.seating-layout {
  display: grid; grid-template-columns: 260px 1fr 300px; gap: 1.5rem; height: 100%;
}

.guests-pool { display: flex; flex-direction: column; padding: 1.5rem; }
.pool-header { display: flex; justify-content: space-between; align-items: center; margin-bottom: 1rem; }
.badge { background: rgba(201, 168, 76, 0.2); color: var(--accent-gold); padding: 0.2rem 0.6rem; border-radius: 12px; font-weight: 600;}
.guests-list { flex: 1; overflow-y: auto; display: flex; flex-direction: column; gap: 0.5rem; }
.guest-item {
  background: rgba(255, 255, 255, 0.05); border: 1px solid rgba(255, 255, 255, 0.05);
  padding: 0.8rem 1rem; border-radius: 8px; cursor: grab; transition: var(--transition); font-size: 0.9rem;
}
.guest-item:hover { border-color: var(--accent-gold); }
.guest-item:active { cursor: grabbing; opacity: 0.5; }

.hall-view { display: flex; flex-direction: column; padding: 1.5rem; }
.hall-header { display: flex; justify-content: space-between; align-items: center; margin-bottom: 1rem; }
.btn-chaos {
  background: rgba(139, 26, 26, 0.1); color: var(--status-red); border: 1px solid var(--accent-red);
  padding: 0.6rem 1.2rem; border-radius: 8px; cursor: pointer; font-weight: 600; transition: 0.3s;
}
.btn-chaos:hover { background: var(--status-red); color: white; box-shadow: 0 0 15px rgba(255,77,77,0.5); }

.hall-canvas {
  flex: 1; position: relative; background: rgba(0,0,0,0.5); border-radius: 12px; overflow: hidden;
}

.table-widget {
  position: absolute;
  background: rgba(26,26,26,0.9);
  border: 2px solid rgba(255, 255, 255, 0.15);
  display: flex; align-items: center; justify-content: center;
  pointer-events: none; /* Let seats receive drop events */
}
.table-widget.shape-round { border-radius: 50%; }
.table-widget.shape-rectangular { border-radius: 12px; }

/* Type Styles */
.table-widget.type-DJ_Booth { background: rgba(139, 26, 26, 0.3); border-style: dashed; }
.table-widget.type-DanceFloor { background: rgba(201, 168, 76, 0.1); border: 2px solid rgba(201, 168, 76, 0.4); border-radius: 16px; }

.table-info { color: var(--accent-gold); font-family: var(--font-heading); font-size: 1.2rem; }

.seat-spot {
  position: absolute; width: 36px; height: 36px; border-radius: 50%;
  background: rgba(0,0,0,0.8); border: 1px dashed rgba(255,255,255,0.3);
  pointer-events: auto; display: flex; align-items: center; justify-content: center; transition: 0.2s;
}
.seat-spot:hover { border-color: var(--accent-gold); }
.seat-spot.occupied { border-style: solid; background: rgba(201,168,76,0.2); border-color: var(--accent-gold); }

.seated-guest {
  width: 100%; height: 100%; border-radius: 50%;
  display: flex; align-items: center; justify-content: center;
  background: var(--accent-gold); color: var(--bg-color); font-size: 0.8rem; font-weight: 600; cursor: grab;
}

.monitor-panel { display: flex; flex-direction: column; padding: 1.5rem; }
.monitor-header { display: flex; justify-content: space-between; align-items: center; margin-bottom: 1rem; }
.pulse-indicator { width: 12px; height: 12px; border-radius: 50%; }
.status-ok { background: var(--status-green); box-shadow: 0 0 10px var(--status-green); }
.status-warning { background: var(--status-orange); box-shadow: 0 0 10px var(--status-orange); }
.status-danger { background: var(--status-red); box-shadow: 0 0 10px var(--status-red); animation: pulse-red 1.5s infinite; }

@keyframes pulse-red { 0% { box-shadow: 0 0 0 0 rgba(255, 77, 77, 0.7); } 70% { box-shadow: 0 0 0 10px rgba(255, 77, 77, 0); } 100% { box-shadow: 0 0 0 0 rgba(255, 77, 77, 0); } }

.warnings-list { display: flex; flex-direction: column; gap: 1rem; overflow-y: auto; flex: 1; }
.warning-card { background: rgba(0,0,0,0.4); border-left: 4px solid; padding: 1rem; border-radius: 0 8px 8px 0; animation: slide-in 0.3s ease-out forwards; }
.warning-card.type-danger { border-left-color: var(--status-red); }
.warning-card.type-warning { border-left-color: var(--status-orange); }
.warning-title { font-weight: 600; margin-bottom: 0.3rem; }
.warning-desc { font-size: 0.85rem; color: var(--text-muted); line-height: 1.4; }

.chaos-animation { animation: shake 0.5s cubic-bezier(.36,.07,.19,.97) both; }
@keyframes shake {
  10%, 90% { transform: translate3d(-1px, 0, 0); }
  20%, 80% { transform: translate3d(2px, 0, 0); }
  30%, 50%, 70% { transform: translate3d(-4px, 0, 0); }
  40%, 60% { transform: translate3d(4px, 0, 0); }
}
@keyframes slide-in { from { opacity: 0; transform: translateX(20px); } to { opacity: 1; transform: translateX(0); } }
</style>
