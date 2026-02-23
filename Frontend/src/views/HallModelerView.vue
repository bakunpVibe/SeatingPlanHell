<template>
  <div class="view-container">
    <div class="header-actions">
      <div>
        <h2>Zaawansowany Model Sali 📐</h2>
        <p class="subtitle">Drag & Drop stołów. Użyj kółka myszy na elemencie by go obrócić. Pociągnij za krawędź by zmienić rozmiar.</p>
      </div>
      <div class="actions">
        <button class="btn-primary" @click="addTable('round', 'GuestTable')">+ Okrągły stół</button>
        <button class="btn-primary" @click="addTable('rectangular', 'GuestTable')">+ Prostokątny stół</button>
        <button class="btn-secondary" @click="addTable('rectangular', 'DJ_Booth')">🎧 DJ / Scena</button>
        <button class="btn-secondary" @click="addTable('rectangular', 'DanceFloor')">🕺 Parkiet</button>
      </div>
    </div>

    <div class="hall-canvas glass-panel" ref="canvasRef">
      <div v-if="tables.length === 0" class="empty-state">
        Brak elementów na sali. Dodaj pierwszy z menu powyżej.
      </div>
      
      <div 
        v-for="table in tables" 
        :key="table.id"
        class="table-widget"
        :class="[
          `shape-${table.shape}`, 
          `type-${table.type}`,
          { 'dragging': activeTableId === table.id && isDragging }
        ]"
        :style="{ 
          left: table.x + 'px', 
          top: table.y + 'px',
          width: table.width + 'px',
          height: table.height + 'px',
          transform: `rotate(${table.rotation}deg)`
        }"
        @mousedown.left="startInteraction(table, $event)"
        @touchstart.prevent="startInteractionTouch(table, $event)"
        @wheel.prevent="rotateTable(table, $event)"
      >
        <!-- Resizer Handles for Rectangular & Elements -->
        <div v-if="table.shape === 'rectangular'" class="resizer br" 
             @mousedown.left.stop="startResize(table, $event, 'br')"
             @touchstart.stop.prevent="startResizeTouch(table, $event, 'br')"></div>
        <div v-if="table.shape === 'rectangular'" class="resizer r" 
             @mousedown.left.stop="startResize(table, $event, 'r')"
             @touchstart.stop.prevent="startResizeTouch(table, $event, 'r')"></div>

      <!-- Control Buttons -->
        <button class="btn-remove-table" @mousedown.left.stop @touchstart.stop.prevent="removeTable(table.id)" @click.stop="removeTable(table.id)" title="Usuń stół">✖</button>

        
        <!-- Table Name and Capacity -->
        <div class="table-info">
          <div class="table-name-wrapper">
            <input v-if="editingNameId === table.id" 
                   type="text" class="inline-name-input" 
                   v-model="tempName" 
                   @blur="saveNameEdit(table)" 
                   @keydown.enter="saveNameEdit(table)"
                   @mousedown.stop @touchstart.stop autofocus />
            <span v-else @dblclick="startNameEdit(table)">
              {{ table.name }}
              <button class="btn-edit-name" @mousedown.left.stop @touchstart.stop.prevent="startNameEdit(table)" @click.stop="startNameEdit(table)" title="Zmień nazwę">✏️</button>
            </span>
          </div>

          <span v-if="table.type === 'GuestTable'" class="capacity">
            <span v-if="editingCapacityId === table.id">
              <input type="number" 
                     class="inline-capacity-input" 
                     v-model="tempCapacity" 
                     @blur="saveCapacityEdit(table)" 
                     @keydown.enter="saveCapacityEdit(table)"
                     @mousedown.stop @touchstart.stop autofocus /> os.
            </span>
            <span v-else 
                  class="clickable-capacity"
                  @mousedown.left.stop="startCapacityEdit(table)" 
                  @touchstart.stop.prevent="startCapacityEdit(table)"
                  @click.stop="startCapacityEdit(table)" 
                  title="Kliknij, aby zmienić liczbę miejsc">
              ({{ table.capacity }} os.)
            </span>
          </span>
        </div>

        <!-- Seat Nodes -->
        <div v-if="table.type === 'GuestTable'" class="seats-container">
          <div v-for="(seat, index) in table.seats" :key="seat.id"
               class="seat-node"
               :class="{ 'dragging': activeSeatId === seat.id && isDragging }"
               :style="{ transform: `translate(${seat.relativeX}px, ${seat.relativeY}px)` }"
               @mousedown.left.stop="startSeatInteraction(table, seat, $event)"
               @touchstart.stop.prevent="startSeatInteractionTouch(table, seat, $event)">
            {{ index + 1 }}
          </div>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup>
import { ref, onMounted, watch } from 'vue'
import axios from 'axios'
import { useHallStore } from '../stores/hall'

const hallStore = useHallStore()
const tables = ref([])
const canvasRef = ref(null)

// Editing Name State
const editingNameId = ref(null)
const tempName = ref("")

// Editing Capacity State
const editingCapacityId = ref(null)
const tempCapacity = ref(0)

// Interaction States
const activeTableId = ref(null)
const activeSeatId = ref(null) // For custom seat dragging
const isDragging = ref(false)
const isResizing = ref(false)
const dragOffset = ref({ x: 0, y: 0 })
const startSize = ref({ w: 0, h: 0, mouseX: 0, mouseY: 0 })

const fetchTables = async () => {
  if (!hallStore.activeHallId) {
    tables.value = []
    return
  }
  const { data } = await axios.get(`/api/tables?hallId=${hallStore.activeHallId}`)
  tables.value = data
}

watch(() => hallStore.activeHallId, fetchTables)

const addTable = async (shape, type) => {
  if (!hallStore.activeHallId) {
    alert("Wybierz lub stwórz najpierw salę!")
    return
  }

  let w = 160, h = 160, cap = 10, name = `Stół ${tables.value.filter(t => t.type === 'GuestTable').length + 1}`
  
  if (shape === 'rectangular' && type === 'GuestTable') { w = 220; h = 120; cap = 12; }
  else if (type === 'DJ_Booth') { w = 300; h = 100; name = "Stół DJ-a"; cap = 0; }
  else if (type === 'DanceFloor') { w = 400; h = 300; name = "Parkiet"; cap = 0; }

  const newTable = {
    hallId: hallStore.activeHallId,
    name: name,
    shape: shape,
    type: type,
    capacity: cap,
    width: w,
    height: h,
    x: 50 + (tables.value.length * 20),
    y: 50 + (tables.value.length * 20),
    rotation: 0
  }
  const { data } = await axios.post('/api/tables', newTable)
  tables.value.push(data)
}

const startNameEdit = (table) => {
  editingNameId.value = table.id
  tempName.value = table.name
}

const saveNameEdit = async (table) => {
  if (editingNameId.value !== table.id) return
  editingNameId.value = null
  if (!tempName.value.trim() || tempName.value === table.name) return

  try {
    await axios.put(`/api/tables/${table.id}/name`, { name: tempName.value })
    table.name = tempName.value
  } catch (e) {
    console.error("Failed to update name", e)
    alert("Błąd aktualizacji nazwy.")
  }
}

const startCapacityEdit = (table) => {
  editingCapacityId.value = table.id
  tempCapacity.value = table.capacity
}

const saveCapacityEdit = async (table) => {
  if (editingCapacityId.value !== table.id) return; // Prevent double trigger
  editingCapacityId.value = null;

  const newCap = parseInt(tempCapacity.value)
  if (isNaN(newCap) || newCap < 1 || newCap === table.capacity) return
  
  let newW = table.width;
  let newH = table.height;
  if (table.shape === 'rectangular') {
    newW = Math.max(220, newCap * 15);
  } else if (table.shape === 'round') {
    newW = Math.max(160, newCap * 15);
    newH = newW;
  }

  try {
    const { data } = await axios.put(`/api/tables/${table.id}/capacity`, { 
      capacity: newCap,
      width: newW,
      height: newH
    })
    
    // Update the table from backend response to get new seats layout
    Object.assign(table, data)
  } catch (e) {
    console.error("Failed to update capacity", e)
    alert("Błąd podczas aktualizacji liczby miejsc.")
  }
}

const removeTable = async (id) => {
  await axios.delete(`/api/tables/${id}`)
  tables.value = tables.value.filter(t => t.id !== id)
}

// Rotate (Wheel)
const rotateTable = async (table, event) => {
  // Rotate by 15 degree increments
  const delta = event.deltaY > 0 ? 15 : -15;
  table.rotation = (table.rotation + delta) % 360;
  await savePosition(table)
}

// Drag & Resize Handlers
const startInteraction = (table, event) => {
  if (
    event.target.classList.contains('resizer') || 
    event.target.classList.contains('btn-remove-table') ||
    event.target.classList.contains('btn-edit-capacity') ||
    event.target.classList.contains('btn-edit-name')
  ) return
  
  activeTableId.value = table.id
  activeSeatId.value = null
  isDragging.value = true
  dragOffset.value = {
    x: event.clientX - table.x,
    y: event.clientY - table.y
  }
  
  document.addEventListener('mousemove', onMouseMove)
  document.addEventListener('mouseup', endInteraction)
}

const startInteractionTouch = (table, event) => {
  if (
    event.target.classList.contains('resizer') || 
    event.target.classList.contains('btn-remove-table') ||
    event.target.classList.contains('btn-edit-capacity') ||
    event.target.classList.contains('btn-edit-name')
  ) return
  
  activeTableId.value = table.id
  activeSeatId.value = null
  isDragging.value = true
  const touch = event.touches[0]
  dragOffset.value = {
    x: touch.clientX - table.x,
    y: touch.clientY - table.y
  }
  
  document.addEventListener('touchmove', onTouchMove, { passive: false })
  document.addEventListener('touchend', endInteraction)
}

const startSeatInteraction = (table, seat, event) => {
  activeTableId.value = table.id
  activeSeatId.value = seat.id
  isDragging.value = true
  dragOffset.value = { x: event.clientX, y: event.clientY }
  
  document.addEventListener('mousemove', onMouseMove)
  document.addEventListener('mouseup', endInteraction)
}

const startSeatInteractionTouch = (table, seat, event) => {
  activeTableId.value = table.id
  activeSeatId.value = seat.id
  isDragging.value = true
  const touch = event.touches[0]
  dragOffset.value = { x: touch.clientX, y: touch.clientY }
  
  document.addEventListener('touchmove', onTouchMove, { passive: false })
  document.addEventListener('touchend', endInteraction)
}

const startResize = (table, event, direction) => {
  activeTableId.value = table.id
  activeSeatId.value = null
  isResizing.value = direction
  startSize.value = {
    w: table.width, h: table.height, 
    mouseX: event.clientX, mouseY: event.clientY,
    seats: (table.seats || []).map(s => ({ id: s.id, relativeX: s.relativeX, relativeY: s.relativeY }))
  }
  document.addEventListener('mousemove', onMouseMove)
  document.addEventListener('mouseup', endInteraction)
}

const startResizeTouch = (table, event, direction) => {
  activeTableId.value = table.id
  activeSeatId.value = null
  isResizing.value = direction
  const touch = event.touches[0]
  startSize.value = {
    w: table.width, h: table.height, 
    mouseX: touch.clientX, mouseY: touch.clientY,
    seats: (table.seats || []).map(s => ({ id: s.id, relativeX: s.relativeX, relativeY: s.relativeY }))
  }
  document.addEventListener('touchmove', onTouchMove, { passive: false })
  document.addEventListener('touchend', endInteraction)
}

const handleMovementLogic = (clientX, clientY) => {
  if (!activeTableId.value) return
  const table = tables.value.find(t => t.id === activeTableId.value)
  if (!table) return

  if (isDragging.value && activeSeatId.value) {
    const seat = table.seats.find(s => s.id === activeSeatId.value)
    if (!seat) return

    const rad = -table.rotation * Math.PI / 180.0
    const dxScreen = clientX - dragOffset.value.x
    const dyScreen = clientY - dragOffset.value.y
    
    const dxTable = dxScreen * Math.Cos(rad) - dyScreen * Math.Sin(rad)
    const dyTable = dxScreen * Math.Sin(rad) + dyScreen * Math.Cos(rad)

    seat.relativeX += dxTable
    seat.relativeY += dyTable
    
    dragOffset.value = { x: clientX, y: clientY }
  } 
  else if (isDragging.value && !activeSeatId.value) {
    table.x = clientX - dragOffset.value.x
    table.y = clientY - dragOffset.value.y
  } 
  else if (isResizing.value) {
    const dx = clientX - startSize.value.mouseX
    const dy = clientY - startSize.value.mouseY
    
    if (table.shape === 'round') {
      const maxD = Math.max(dx, dy)
      table.width = Math.max(100, startSize.value.w + maxD)
      table.height = table.width
    } else {
      if (isResizing.value === 'br') {
        table.width = Math.max(100, startSize.value.w + dx)
        table.height = Math.max(100, startSize.value.h + dy)
      } else if (isResizing.value === 'r') {
        table.width = Math.max(100, startSize.value.w + dx)
      }
    }

    const scaleX = table.width / startSize.value.w
    const scaleY = table.height / startSize.value.h

    if (table.seats && startSize.value.seats) {
      table.seats.forEach(seat => {
        const orig = startSize.value.seats.find(s => s.id === seat.id)
        if (orig) {
          seat.relativeX = orig.relativeX * scaleX
          seat.relativeY = orig.relativeY * scaleY
        }
      })
    }
  }
}

const onMouseMove = (event) => handleMovementLogic(event.clientX, event.clientY)
const onTouchMove = (event) => {
  event.preventDefault()
  handleMovementLogic(event.touches[0].clientX, event.touches[0].clientY)
}

const endInteraction = async () => {
  if (activeTableId.value) {
    const table = tables.value.find(t => t.id === activeTableId.value)
    if (table) {
      if (activeSeatId.value) {
        await axios.put(`/api/tables/${table.id}/seats/positions`, table.seats)
      } else if (isResizing.value) {
        await savePosition(table)
        if (table.seats && table.seats.length) {
            await axios.put(`/api/tables/${table.id}/seats/positions`, table.seats)
        }
      } else {
        await savePosition(table)
      }
    }
  }
  activeTableId.value = null
  activeSeatId.value = null
  isDragging.value = false
  isResizing.value = false
  document.removeEventListener('mousemove', onMouseMove)
  document.removeEventListener('mouseup', endInteraction)
  document.removeEventListener('touchmove', onTouchMove)
  document.removeEventListener('touchend', endInteraction)
}

const savePosition = async (table) => {
  await axios.put(`/api/tables/${table.id}/position`, {
    x: table.x,
    y: table.y,
    width: table.width,
    height: table.height,
    rotation: table.rotation
  })
}

onMounted(fetchTables)
</script>

<style scoped>
.view-container { display: flex; flex-direction: column; gap: 1.5rem; height: 100%; }
.header-actions { display: flex; justify-content: space-between; align-items: center; }
.header-actions h2 { color: var(--accent-gold); font-size: 2rem; }
.actions { display: flex; gap: 0.8rem; align-items: center; }
.capacity-input { display: flex; align-items: center; gap: 0.5rem; color: var(--text-muted); font-size: 0.9rem; }
.input-field { width: 60px; padding: 0.4rem; border-radius: 4px; border: 1px solid rgba(255,255,255,0.2); background: rgba(0,0,0,0.5); color: white; text-align: center; }

.hall-canvas {
  flex: 1;
  position: relative;
  overflow: hidden;
  background: rgba(0,0,0,0.5);
  border: 1px dashed rgba(255,255,255,0.1);
  background-image: radial-gradient(rgba(255,255,255,0.05) 1px, transparent 1px);
  background-size: 40px 40px;
}

.table-widget {
  position: absolute;
  background: var(--panel-bg);
  border: 2px solid rgba(255, 255, 255, 0.1);
  display: flex;
  align-items: center;
  justify-content: center;
  cursor: grab;
  box-shadow: 0 10px 20px rgba(0,0,0,0.5);
  transition: border-color 0.2s, box-shadow 0.2s;
  user-select: none;
}
.table-widget.shape-round { border-radius: 50%; }
.table-widget.shape-rectangular { border-radius: 12px; }

/* Type Styles */
.table-widget.type-DJ_Booth { background: rgba(139, 26, 26, 0.3); border-style: dashed; }
.table-widget.type-DanceFloor { background: rgba(201, 168, 76, 0.1); border: 2px solid rgba(201, 168, 76, 0.4); border-radius: 16px; }

.table-widget:hover { border-color: rgba(201, 168, 76, 0.4); }
.table-widget.dragging {
  cursor: grabbing;
  border-color: var(--accent-gold);
  box-shadow: 0 15px 30px rgba(201, 168, 76, 0.2);
  z-index: 100;
}

.table-info {
  text-align: center;
  font-family: var(--font-heading);
  color: var(--accent-gold);
  font-size: 1.1rem;
  pointer-events: none;
}
.table-name-wrapper { position: relative; display: inline-block; pointer-events: auto; }
.btn-edit-name {
  background: transparent; border: none; font-size: 0.8rem; cursor: pointer;
  opacity: 0; transition: 0.2s; position: absolute; right: -20px; top: 0;
}
.table-name-wrapper:hover .btn-edit-name { opacity: 1; }
.inline-name-input {
  background: var(--bg-color); color: var(--accent-gold); border: 1px solid var(--accent-gold);
  border-radius: 4px; font-family: var(--font-heading); font-size: 1.1rem; text-align: center;
  width: 120px; outline: none; padding: 0.1rem;
}

.table-info .capacity { display: block; font-family: var(--font-ui); font-size: 0.8rem; color: var(--text-muted); pointer-events: auto; }
.clickable-capacity { cursor: pointer; padding: 0.2rem; border-radius: 4px; transition: background 0.2s; }
.clickable-capacity:hover { background: rgba(255, 255, 255, 0.1); color: white; }
.inline-capacity-input {
  width: 40px; padding: 0.1rem; font-size: 0.8rem;
  background: var(--bg-color); color: white; border: 1px solid var(--accent-gold);
  border-radius: 4px; text-align: center; outline: none;
}

/* Seats Container */
.seats-container {
  position: absolute;
  top: 50%; left: 50%;
  width: 0; height: 0;
  pointer-events: none;
}
.seat-node {
  position: absolute;
  width: 24px; height: 24px;
  background: var(--bg-color);
  border: 2px solid var(--accent-gold);
  border-radius: 50%;
  display: flex; align-items: center; justify-content: center;
  font-size: 0.7rem; color: var(--text-main); font-weight: bold;
  pointer-events: auto; cursor: grab;
  /* Centering adjustment so relativeX/Y means center of seat */
  margin-left: -12px; margin-top: -12px;
  transition: box-shadow 0.2s, background 0.2s;
}
.seat-node:hover { background: rgba(201, 168, 76, 0.2); }
.seat-node.dragging { cursor: grabbing; background: var(--accent-gold); color: black; box-shadow: 0 0 10px var(--accent-gold); z-index: 50; }

/* Resizers */
.resizer {
  position: absolute;
  width: 10px; height: 10px;
  background: var(--text-main);
  border: 1px solid var(--accent-gold);
  opacity: 0; transition: 0.2s;
  z-index: 10;
}
.resizer.br { bottom: -5px; right: -5px; cursor: se-resize; }
.resizer.r { right: -5px; top: calc(50% - 5px); cursor: ew-resize; }
.table-widget:hover .resizer { opacity: 1; }

.btn-remove-table {
  position: absolute;
  top: -10px; right: -10px;
  width: 24px; height: 24px;
  border-radius: 50%;
  background: var(--status-red);
  color: white; border: none;
  display: flex; align-items: center; justify-content: center;
  cursor: pointer; opacity: 0; transition: var(--transition);
  z-index: 11;
}
.table-widget:hover .btn-remove-table { opacity: 1; }



.empty-state {
  position: absolute; top: 50%; left: 50%;
  transform: translate(-50%, -50%);
  color: var(--text-muted); font-style: italic;
}
</style>
