import { createRouter, createWebHistory } from 'vue-router'
import LandingView from './views/LandingView.vue'
import GuestsView from './views/GuestsView.vue'
import RelationsView from './views/RelationsView.vue'
import HallModelerView from './views/HallModelerView.vue'
import SeatingView from './views/SeatingView.vue'
import { useAuthStore } from './stores/auth'

const router = createRouter({
    history: createWebHistory(),
    routes: [
        { path: '/', component: LandingView, meta: { public: true } },
        { path: '/guests', component: GuestsView },
        { path: '/relations', component: RelationsView },
        { path: '/hall-modeler', component: HallModelerView },
        { path: '/seating', component: SeatingView }
    ]
})

router.beforeEach((to, from, next) => {
    const authStore = useAuthStore()
    if (!to.meta.public && !authStore.isAuthenticated()) {
        next('/')
    } else if (to.path === '/' && authStore.isAuthenticated()) {
        next('/guests')
    } else {
        next()
    }
})

export default router
