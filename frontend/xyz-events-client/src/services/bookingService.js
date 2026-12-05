import axiosClient from '../api/axiosClient';

export const bookingService = {
  async createBooking(eventId, notes = '') {
    const { data } = await axiosClient.post('/bookings', { eventId, notes });
    return data;
  },
  async getMyBookings() {
    const { data } = await axiosClient.get('/bookings/my');
    return data;
  },
  async getAllBookings() {
    const { data } = await axiosClient.get('/bookings/all');
    return data;
  },
  async cancelBooking(bookingId) {
    const { data } = await axiosClient.patch(`/bookings/${bookingId}/cancel`);
    return data;
  },
  async getEventParticipants(eventId) {
    const { data } = await axiosClient.get(`/bookings/event/${eventId}/participants`);
    return data;
  },
  async markAttendance(bookingId, attended) {
    const { data } = await axiosClient.patch(`/bookings/${bookingId}/attendance`, { attended });
    return data;
  },
};
