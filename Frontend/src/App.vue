<template>
  <div class="app-container" :class="{ 'no-sidebar': !authStore.isAuthenticated() }">
    <!-- Top Bar for Mobile / Sidebar for Desktop -->
    <aside v-if="authStore.isAuthenticated()" class="sidebar-left glass-panel">
      <div class="sidebar-header-mobile">
        <h1 class="brand-title">Seating Plan <span class="accent-text">Hell</span></h1>
        
        <div class="sidebar-footer">
          <div v-if="authStore.user" class="user-info">
            <img v-if="authStore.user.googleProfilePictureUrl" :src="authStore.user.googleProfilePictureUrl" class="avatar" />
            <span class="user-name">{{ authStore.user.name }}</span>
          </div>
          <button class="btn-ghost logout-btn" @click="authStore.logout()">🚪</button>
        </div>
      </div>
      
      <div class="hall-selector-widget">
        <div class="hall-header">
          <label>Wybór Sali</label>
          <button class="btn-ghost btn-tiny" @click="showHallModal = true" title="Nowy Model Sali">+</button>
        </div>
        <select v-model="hallStore.activeHallId" class="hall-select" v-if="hallStore.halls.length">
          <option v-for="h in hallStore.halls" :key="h.id" :value="h.id">
            {{ h.name }}
          </option>
        </select>
        <div v-else class="empty-hall">Brak sal ☝️</div>
      </div>

      <nav class="main-nav">
        <router-link to="/guests" class="nav-link"><span class="icon">👥</span><span class="text">Goście</span></router-link>
        <router-link to="/relations" class="nav-link"><span class="icon">💔</span><span class="text">Relacje</span></router-link>
        <router-link to="/hall-modeler" class="nav-link"><span class="icon">📐</span><span class="text">Model</span></router-link>
        <router-link to="/seating" class="nav-link"><span class="icon">🍷</span><span class="text">Miejsca</span></router-link>
      </nav>
    </aside>

    <main class="workspace" :class="{ 'full-screen': !authStore.isAuthenticated() }">
      <router-view></router-view>
    </main>

    <!-- Custom Modal for New Hall -->
    <div v-if="showHallModal" class="modal-backdrop" @click.self="showHallModal = false">
      <div class="modal-content glass-panel">
        <h3>Nowa Sala Weselna</h3>
        <p>Podaj nazwę dla nowej konfiguracji sali.</p>
        <input type="text" v-model="newHallName" placeholder="np. Sala Kryształowa" class="modal-input" @keyup.enter="confirmNewHall" autofocus />
        <div class="modal-actions">
          <button class="btn-ghost" @click="showHallModal = false">Anuluj</button>
          <button class="btn-primary" @click="confirmNewHall">Utwórz</button>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup>
import { ref, onMounted, watch } from 'vue'
import { useAuthStore } from './stores/auth'
import { useHallStore } from './stores/hall'

const authStore = useAuthStore()
const hallStore = useHallStore()

// Modal State
const showHallModal = ref(false)
const newHallName = ref("")

const confirmNewHall = async () => {
  if (newHallName.value.trim()) {
    await hallStore.createHall(newHallName.value.trim());
    showHallModal.value = false;
    newHallName.value = "";
  }
}

watch(() => authStore.isAuthenticated(), (isAuth) => {
  if (isAuth) hallStore.fetchHalls()
})

onMounted(() => {
  if (authStore.isAuthenticated()) {
    hallStore.fetchHalls()
  }
})
</script>

<style scoped>
.sidebar-header-mobile { display: block; }
.main-nav {
  display: flex;
  flex-direction: column;
  gap: 0.8rem;
  margin-top: 2rem;
}
.nav-link {
  display: flex; align-items: center; gap: 0.8rem;
  color: var(--text-muted);
  text-decoration: none;
  font-weight: 500;
  padding: 0.8rem 1rem;
  border-radius: 8px;
  background: rgba(255, 255, 255, 0.05);
  border: 1px solid transparent;
  transition: var(--transition);
}
.nav-link:hover {
  background: rgba(255, 255, 255, 0.1);
}
.nav-link.router-link-active {
  color: var(--accent-gold);
  border-color: var(--accent-gold);
  background: rgba(201, 168, 76, 0.1);
  box-shadow: 0 0 10px rgba(201, 168, 76, 0.2);
}
.sidebar-footer {
  margin-top: auto;
  display: flex;
  flex-direction: column;
  gap: 1rem;
  border-top: 1px dashed rgba(255,255,255,0.1);
  padding-top: 1rem;
}
.user-info { display: flex; align-items: center; gap: 0.8rem; }
.avatar { width: 32px; height: 32px; border-radius: 50%; border: 1px solid var(--accent-gold); }
.user-name { font-weight: 600; font-size: 0.9rem; }
.logout-btn { padding: 0.4rem 0.8rem; font-size: 1rem; display: flex; align-items: center; justify-content: center; }

.app-container.no-sidebar { display: block; padding: 0; }
.workspace.full-screen { border: none; padding: 0; background: transparent; border-radius: 0; }

.hall-selector-widget {
  margin-top: 1.5rem;
  background: rgba(0,0,0,0.3);
  padding: 1rem;
  border-radius: 8px;
  border: 1px solid rgba(255,255,255,0.05);
}
.hall-header { display: flex; justify-content: space-between; align-items: center; margin-bottom: 0.5rem; }
.hall-header label { font-size: 0.8rem; color: var(--text-muted); text-transform: uppercase; letter-spacing: 1px; }
.btn-tiny { padding: 0.1rem 0.4rem; font-size: 1rem; color: var(--accent-gold); }
.hall-select {
  width: 100%; padding: 0.5rem; background: var(--panel-bg); color: white; border: 1px solid rgba(255,255,255,0.2); border-radius: 6px; outline: none; transition: 0.2s;
}
.hall-select:focus { border-color: var(--accent-gold); }
.empty-hall { font-size: 0.8rem; color: var(--status-orange); text-align: center; font-style: italic; }

/* MODAL STYLES */
.modal-backdrop {
  position: fixed; top: 0; left: 0; right: 0; bottom: 0;
  background: rgba(0,0,0,0.8); backdrop-filter: blur(5px);
  display: flex; align-items: center; justify-content: center; z-index: 1000;
}
.modal-content {
  background: var(--panel-bg); padding: 2rem; border-radius: 12px; width: 90%; max-width: 400px;
  border: 1px solid var(--accent-gold); text-align: center;
}
.modal-content h3 { color: var(--accent-gold); margin-bottom: 0.5rem; }
.modal-content p { color: var(--text-muted); font-size: 0.9rem; margin-bottom: 1.5rem; }
.modal-input {
  width: 100%; padding: 0.8rem; border-radius: 8px; border: 1px solid rgba(255,255,255,0.2);
  background: rgba(0,0,0,0.5); color: white; margin-bottom: 1.5rem; font-family: var(--font-ui); font-size: 1rem; outline: none;
}
.modal-input:focus { border-color: var(--accent-gold); }
.modal-actions { display: flex; justify-content: space-between; gap: 1rem; }
.modal-actions button { flex: 1; padding: 0.8rem; }

/* RESPONSIVE MOBILE RWD (iPhone 12/15 Pro support ~390px, using max 768px for trigger) */
@media (max-width: 768px) {
  .app-container {
    flex-direction: column;
    padding: 0;
  }
  .sidebar-left {
    width: 100%;
    padding: 1rem;
    border-right: none;
    border-bottom: 1px solid rgba(255,255,255,0.1);
    display: flex;
    flex-direction: column;
    z-index: 50;
  }
  .sidebar-header-mobile {
    display: flex;
    justify-content: space-between;
    align-items: center;
  }
  .brand-title { font-size: 1.2rem; margin: 0; }
  .sidebar-footer { border-top: none; padding-top: 0; margin-top: 0; flex-direction: row; align-items: center; }
  .user-info { display: none; /* hide name on mobile */ }
  
  .hall-selector-widget { margin-top: 1rem; padding: 0.5rem; display: flex; align-items: center; gap: 1rem; }
  .hall-header { margin-bottom: 0; flex-shrink: 0; }
  .hall-header label { display: none; } /* Hide label */
  
  /* Bottom Nav transition */
  .main-nav {
    position: fixed;
    bottom: 0; left: 0; right: 0;
    flex-direction: row;
    justify-content: space-around;
    background: var(--panel-bg);
    margin: 0; padding: 0.5rem;
    border-top: 1px solid var(--accent-gold);
    z-index: 100;
  }
  .nav-link {
    flex-direction: column;
    gap: 0.2rem; padding: 0.5rem;
    font-size: 0.7rem; border: none; background: transparent;
  }
  .nav-link.router-link-active { background: transparent; box-shadow: none; border-bottom: 2px solid var(--accent-gold); border-radius: 0; }
  .nav-link .icon { font-size: 1.4rem; }
  
  .workspace { padding-bottom: 80px; /* Leave space for bottom nav */ padding-top: 1rem; }
}
</style>
