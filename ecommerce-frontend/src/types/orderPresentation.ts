import { OrderStatus } from './index';

export const orderStatusLabels: Record<OrderStatus, string> = {
    [OrderStatus.Pending]: 'Pending',
    [OrderStatus.Confirmed]: 'Confirmed',
    [OrderStatus.Processing]: 'Processing',
    [OrderStatus.Shipped]: 'Shipped',
    [OrderStatus.Delivered]: 'Delivered',
    [OrderStatus.Cancelled]: 'Cancelled',
    [OrderStatus.Refunded]: 'Refunded',
};

export const orderStatusColors: Record<OrderStatus, string> = {
    [OrderStatus.Pending]: 'badge-warning',
    [OrderStatus.Confirmed]: 'badge-info',
    [OrderStatus.Processing]: 'badge-info',
    [OrderStatus.Shipped]: 'badge-info',
    [OrderStatus.Delivered]: 'badge-success',
    [OrderStatus.Cancelled]: 'badge-danger',
    [OrderStatus.Refunded]: 'badge-neutral',
};

export const fulfillmentSteps = [OrderStatus.Pending, OrderStatus.Confirmed, OrderStatus.Processing, OrderStatus.Shipped, OrderStatus.Delivered];
