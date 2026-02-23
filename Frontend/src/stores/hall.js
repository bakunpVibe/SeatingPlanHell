import { defineStore } from 'pinia'
import { ref } from 'vue'
import axios from 'axios'

export const useHallStore = defineStore('hall', () => {
    const halls = ref([])
    const activeHallId = ref(null)

    const fetchHalls = async () => {
        const { data } = await axios.get('/api/halls')
        halls.value = data
        if (data.length > 0 && !activeHallId.value) {
            activeHallId.value = data[0].id
        }
    }

    const createHall = async (name) => {
        const { data } = await axios.post('/api/halls', { name })
        halls.value.unshift(data)
        activeHallId.value = data.id
        return data
    }

    const renameHall = async (id, newName) => {
        await axios.put(`/api/halls/${id}`, { name: newName })
        const h = halls.value.find(x => x.id === id)
        if (h) h.name = newName
    }

    const deleteHall = async (id) => {
        await axios.delete(`/api/halls/${id}`)
        halls.value = halls.value.filter(x => x.id !== id)
        if (activeHallId.value === id) {
            activeHallId.value = halls.value.length ? halls.value[0].id : null
        }
    }

    return {
        halls,
        activeHallId,
        fetchHalls,
        createHall,
        renameHall,
        deleteHall
    }
})
