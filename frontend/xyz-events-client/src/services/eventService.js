import axiosClient from '../api/axiosClient';

export const eventService = {
  async getPublishedEvents(params = {}) {
    const { data } = await axiosClient.get('/events', { params });
    return data;
  },
  async getManagedEvents(params = {}) {
    const { data } = await axiosClient.get('/events/manage', { params });
    return data;
  },
  async getEventById(id) {
    const { data } = await axiosClient.get(`/events/${id}`);
    return data;
  },
  async createEvent(payload) {
    const { data } = await axiosClient.post('/events', payload);
    return data;
  },
  async updateEvent(id, payload) {
    const { data } = await axiosClient.put(`/events/${id}`, payload);
    return data;
  },
  async deleteEvent(id) {
    await axiosClient.delete(`/events/${id}`);
  },
  async publishEvent(id) {
    const { data } = await axiosClient.patch(`/events/${id}/publish`);
    return data;
  },
  async cancelEvent(id) {
    const { data } = await axiosClient.patch(`/events/${id}/cancel`);
    return data;
  },
};
