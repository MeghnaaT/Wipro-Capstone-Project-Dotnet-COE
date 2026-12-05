import axiosClient from '../api/axiosClient';

export const notificationService = {
  async getMyNotifications() {
    const { data } = await axiosClient.get('/notifications/my');
    return data;
  },
  async markAsRead(id) {
    const { data } = await axiosClient.patch(`/notifications/${id}/read`);
    return data;
  },
  async markAllAsRead() {
    const { data } = await axiosClient.patch('/notifications/read-all');
    return data;
  },
  async sendEventReminders(eventId) {
    const { data } = await axiosClient.post(`/notifications/send-reminders/${eventId}`);
    return data;
  },
};
